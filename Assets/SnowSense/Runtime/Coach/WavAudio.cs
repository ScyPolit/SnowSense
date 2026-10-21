using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SnowSense.Coach
{
    public static class WavAudio
    {
        public static AudioClip Decode(byte[] data)
        {
            Read(data,out var samples,out int channels,out int frequency);
            var clip=AudioClip.Create("Online coach speech",samples.Length/channels,channels,frequency,false);
            clip.SetData(samples,0);return clip;
        }
        public static void Read(byte[] data,out float[] samples,out int channels,out int frequency)
        {
            samples=null;channels=frequency=0;
            if(data==null || data.Length<44 || data.Length>16*1024*1024 || Encoding.ASCII.GetString(data,0,4)!="RIFF" || Encoding.ASCII.GetString(data,8,4)!="WAVE") throw new ArgumentException("Invalid speech WAV");
            int format=0,bits=0,dataStart=-1,dataLength=0;
            using var stream=new MemoryStream(data);using var reader=new BinaryReader(stream);
            long cursor=12;
            while(cursor+8<=data.Length) {
                stream.Position=cursor;string id=Encoding.ASCII.GetString(reader.ReadBytes(4));uint size=reader.ReadUInt32();long start=cursor+8;
                if(id=="fmt " && size>=16 && start+16<=data.Length) {format=reader.ReadUInt16();channels=reader.ReadUInt16();frequency=reader.ReadInt32();reader.ReadInt32();reader.ReadUInt16();bits=reader.ReadUInt16();}
                if(id=="data") {dataStart=(int)start;dataLength=(int)Math.Min((long)size,data.Length-start);break;}
                cursor=start+size+(size%2);
            }
            if(dataStart<0 || channels<1 || channels>2 || frequency<8000 || frequency>96000 || !(format==1&&bits==16 || format==3&&bits==32)) throw new ArgumentException("Unsupported speech WAV");
            int count=dataLength/(bits/8);count-=count%channels;
            if(count<channels*frequency/10 || count>(long)channels*frequency*180) throw new ArgumentException("Invalid speech duration");
            samples=new float[count];stream.Position=dataStart;
            for(int i=0;i<count;i++) {float value=format==1?reader.ReadInt16()/32768f:reader.ReadSingle();samples[i]=float.IsFinite(value)?Mathf.Clamp(value,-1,1):0;}
        }
    }
}
