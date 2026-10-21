"""Publish verified local packages using the existing Git Credential Manager login.

Credentials remain in memory. A draft becomes public to repository readers only
after every uploaded asset has the expected size and GitHub SHA-256 digest.
"""
import argparse
import hashlib
import json
import mimetypes
import os
from pathlib import Path
import subprocess
import time
import urllib.error
import urllib.parse
import urllib.request

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--version',default='0.6.2')
parser.add_argument('--directory',default='handoff/release/v0.6.2')
parser.add_argument('--repository',default='ScyPolit/SnowSense')
parser.add_argument('--preflight',action='store_true')
args=parser.parse_args()
directory=(ROOT/args.directory).resolve()
if not directory.is_relative_to(ROOT/'handoff/release'):
    raise SystemExit('Release directory must stay inside handoff/release')
env={**os.environ,'GIT_TERMINAL_PROMPT':'0','GCM_INTERACTIVE':'never'}
credential=subprocess.run(['git','credential','fill'],cwd=ROOT,input='protocol=https\nhost=github.com\n\n',text=True,capture_output=True,env=env,check=True)
fields=dict(line.split('=',1) for line in credential.stdout.splitlines() if '=' in line)
token=fields.get('password')
if not token:raise SystemExit('No existing GitHub credential found')

class SafeRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,req,fp,code,msg,headers,newurl):
        result=super().redirect_request(req,fp,code,msg,headers,newurl)
        if result and urllib.parse.urlparse(req.full_url).hostname!=urllib.parse.urlparse(newurl).hostname:
            result.remove_header('Authorization');result.remove_header('Cookie')
        return result
opener=urllib.request.build_opener(SafeRedirect())
base='https://api.github.com/repos/'+args.repository
headers={'Authorization':'Bearer '+token,'Accept':'application/vnd.github+json','X-GitHub-Api-Version':'2022-11-28','User-Agent':'SnowSense-release'}
def request(method,url,payload=None,file=None):
    parsed=urllib.parse.urlparse(url)
    if parsed.scheme!='https' or parsed.hostname not in {'api.github.com','uploads.github.com'}:
        raise ValueError('Unexpected API host')
    h=dict(headers);data=None
    if payload is not None:data=json.dumps(payload,ensure_ascii=False).encode('utf-8');h['Content-Type']='application/json'
    if file:
        h['Content-Type']=mimetypes.guess_type(file.name)[0] or 'application/octet-stream';h['Content-Length']=str(file.stat().st_size)
        with file.open('rb') as stream:
            with opener.open(urllib.request.Request(url,data=stream,headers=h,method=method),timeout=300) as response:return json.load(response)
    with opener.open(urllib.request.Request(url,data=data,headers=h,method=method),timeout=60) as response:
        return json.load(response) if response.status!=204 else None
def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda:stream.read(1048576),b''):h.update(chunk)
    return h.hexdigest()
def release_for_tag(tag):
    try:return request('GET',base+'/releases/tags/'+urllib.parse.quote(tag,safe=''))
    except urllib.error.HTTPError as error:
        if error.code==404:return None
        raise

def main():
    repo=request('GET',base);user=request('GET','https://api.github.com/user');tag='v'+args.version
    if repo.get('visibility')!='private':raise RuntimeError('Expected the existing private repository')
    release=release_for_tag(tag)
    print(json.dumps({'account':user['login'],'repository':repo['full_name'],'visibility':repo['visibility'],'defaultBranch':repo['default_branch'],'tag':tag,'existingRelease':bool(release)},ensure_ascii=True),flush=True)
    if args.preflight:return
    manifest_path=directory/('SHA256-'+args.version+'.json');manifest=json.loads(manifest_path.read_text(encoding='utf-8'))
    commit=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip()
    if commit!=manifest['sourceCommit']:raise RuntimeError('Source archive must match the current release commit')
    remote_tag=request('GET',base+'/git/ref/tags/'+tag)['object']
    tagged=remote_tag['sha']
    if remote_tag['type']=='tag':tagged=request('GET',base+'/git/tags/'+tagged)['object']['sha']
    if tagged!=commit:raise RuntimeError('Remote release tag does not match packaged source')
    paths=[]
    for row in manifest['files']:
        path=directory/row['name']
        if path.stat().st_size!=row['bytes'] or digest(path)!=row['sha256']:raise RuntimeError('Package checksum mismatch: '+path.name)
        paths.append(path)
    paths.append(manifest_path)
    notes=(ROOT/'docs/RELEASE-v006.md').read_text(encoding='utf-8')
    if release and not release['draft']:raise RuntimeError('The release is already published; refusing to replace it')
    if release is None:
        try:release=request('POST',base+'/releases',{'tag_name':tag,'target_commitish':commit,'name':'SnowSense '+tag+' - PICO standalone delivery','body':notes,'draft':True,'prerelease':False})
        except (urllib.error.URLError,TimeoutError):
            release=release_for_tag(tag)
            if release is None:raise
    directory.mkdir(parents=True,exist_ok=True)
    (directory/'upload-state.json').write_text(json.dumps({'releaseId':release['id'],'tag':tag,'commit':commit}),encoding='utf-8')
    upload=release['upload_url'].split('{',1)[0]
    for path in paths:
        expected='sha256:'+digest(path)
        existing=request('GET',release['assets_url'])
        asset=next((a for a in existing if a['name']==path.name),None)
        if asset and asset.get('digest')==expected and asset['size']==path.stat().st_size:
            print('Already verified: '+path.name,flush=True);continue
        if asset:raise RuntimeError('Unexpected existing draft asset: '+path.name)
        print('Uploading: '+path.name+' ('+str(path.stat().st_size)+' bytes)',flush=True)
        for attempt in range(3):
            try:
                asset=request('POST',upload+'?'+urllib.parse.urlencode({'name':path.name}),file=path);break
            except (urllib.error.URLError,TimeoutError):
                matches=request('GET',release['assets_url']);asset=next((a for a in matches if a['name']==path.name),None)
                if asset and asset.get('digest')==expected and asset['size']==path.stat().st_size:break
                if asset or attempt==2:raise
                time.sleep(2)
        if asset.get('digest')!=expected or asset['size']!=path.stat().st_size or asset['state']!='uploaded':raise RuntimeError('GitHub asset verification failed: '+path.name)
        print('Verified: '+path.name,flush=True)
    remote=request('GET',release['assets_url'])
    if {a['name'] for a in remote}!={p.name for p in paths}:raise RuntimeError('Remote release asset inventory mismatch')
    release=request('PATCH',release['url'],{'draft':False,'prerelease':False,'make_latest':'true'})
    published=request('GET',release['url'])
    if published['draft'] or published['prerelease'] or not published['published_at']:raise RuntimeError('Release publication not confirmed')
    result={'repository':args.repository,'tag':tag,'commit':commit,'url':published['html_url'],'publishedAt':published['published_at'],'private':True,'assets':[{'name':a['name'],'bytes':a['size'],'digest':a['digest'],'url':a['browser_download_url']} for a in remote]}
    (directory/'published.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result,ensure_ascii=True),flush=True)

if __name__=='__main__':
    try:main()
    except urllib.error.HTTPError as error:raise SystemExit('GitHub API failed with HTTP '+str(error.code)) from None
