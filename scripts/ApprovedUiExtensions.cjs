// User-requested controls added to the accepted design in memory. The approved source files stay intact.
module.exports=function installFollowSettings(){
 const groups={menus:[['followMainMenu','主菜单'],['followModeSelect','模式选择'],['followTrackSelect','雪道选择'],['followEquipment','滑雪装备'],['followSettings','设置页面']],activity:[['followSkiing','滑行 HUD'],['followPaused','暂停菜单'],['followResults','结算页面'],['followCalibration','方向与触地校准'],['followDeviceTest','外设自检']]};
 categories.push(['following','界面跟随','layout']);
 for(const [field]of Object.values(groups).flat())defaults[field]=false;
 settingKeys.following=Object.values(groups).flat().map(row=>row[0]);
 window.followGroup='menus';
 const originalContent=settingContent;
 settingContent=function(){
  if(category==='following')return '<div class="segmented">'+[['menus','菜单页面'],['activity','滑行与辅助']].map(([id,name])=>`<button type="button" data-follow-group="${id}" class="${window.followGroup===id?'active':''}">${name}</button>`).join('')+'</div>'+groups[window.followGroup].map(([field,name])=>toggle(field,name)).join('')+'<div class="notice">开启：固定在头显视野四周。关闭：保持场景中的方向，转头时可自由查看。各页独立保存，默认全部关闭。</div>';
  return originalContent().replace('界面保持固定于视野四周。大小和留白在本预览的滑行 HUD 中可直接查看。','页面是否跟随头显可在“界面跟随”中逐页选择。大小和留白可独立调整。');
 };
 const originalPage=renderers.settings;
 renderers.settings=()=>originalPage().replace('<p class="settings-description">undefined</p>','<p class="settings-description">为每个页面单独选择是否固定在头显视野中。</p>');
};
