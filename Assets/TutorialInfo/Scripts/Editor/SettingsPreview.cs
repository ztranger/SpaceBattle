using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SpaceBattle.Game;
using SpaceBattle.Game.UI;
using SpaceBattle.Meta;

static class SettingsPreview {
    class Store : ISaveStore {
        public void SetString(string key,string value){}
        public string GetString(string key,string fallback=null)=>fallback;
        public bool Has(string key)=>false;
        public void Flush(){}
        public void Delete(string key){}
    }
    [MenuItem("SpaceBattle/Settings LocTests")]
    static void CheckLoc(){
        ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter{testMode=TestMode.EditMode, groupNames=new[]{"SpaceBattle.Tests.LocTests"}}));
    }
    [MenuItem("SpaceBattle/Settings Tests")]
    static void Tests(){
        var names=new[]{"SettingsShowSelectedStyleAndSwitchStates","SettingsWithoutDeviceOptionsKeepAllControlsInBounds","SettingsWorkAtOnceAndLeadBackToTheHangar","BridgeSelectionSurvivesRotationAndOpensTheSelectedShip","RemindersAreOfferedAfterADuelAndSwitchedInTheSettings","SystemBackLeadsThroughTheMenuLikeTheButtons","ShipArtSelectionUpdatesTheHangar","SystemBackNeverDropsADuel","ABattleWaitsWhileTheSettingsAreOpen"};
        ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,groupNames=names.Select(n=>"SpaceBattle.PlayTests.AppFlowTests."+n).ToArray()}));
    }
    [MenuItem("SpaceBattle/Settings Preview")]
    static void Preview(){
        string lang=Loc.Language;
        var data=GameContent.Load();
        try {
            foreach(bool wide in new[]{false,true}){
                Render("Main",wide);
                Render("Match",wide);
                Render("English",wide);
                Render("Toy",wide,ShipArtStyle.Cartoon);
                Render("Steel",wide,ShipArtStyle.Realistic);
                Render("Tall",wide,extra:460);
            }
        }finally{Loc.SetLanguage(lang);}
        void Render(string name,bool wide,ShipArtStyle style=ShipArtStyle.Classic,bool locked=false,int extra=0){
            data.SetShipArtStyle(style);
            var p=new ProfileService(new Store(),data.Db,data.Balance);
            var profile=p.Profile;
            if(name=="Steel"||name=="English") profile.optionsOff=22;
            profile.shipArtStyle=style;
            Loc.SetLanguage(name=="English"?"en":"ru");
            var layout=wide?ScreenLayout.Landscape:ScreenLayout.Portrait;
            var size=layout.DesignSize()+new Vector2(0,extra);
            var scene=EditorSceneManager.NewPreviewScene();
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary((int)size.x/2,(int)size.y/2,24);
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try {
                var go=new GameObject("CardCanvas",typeof(RectTransform),typeof(Canvas));
                SceneManager.MoveGameObjectToScene(go,scene);
                var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                var host=(RectTransform)go.transform;host.sizeDelta=size;
                var cameraGo=new GameObject("Preview camera",typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraGo,scene);
                var cam=cameraGo.GetComponent<Camera>();cam.scene=scene;cam.orthographic=true;
                cam.orthographicSize=size.y/2;cam.transform.position=Vector3.back*100;
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Theme.Ink;cam.targetTexture=rt;canvas.worldCamera=cam;
                var art=style==ShipArtStyle.Cartoon?MenuSprite.Spaceport:style==ShipArtStyle.Realistic?MenuSprite.Bridge:MenuSprite.Orbit;
                var bg=UiFactory.Art(host,0,0,size.x,size.y,art);
                var r=bg.sprite.rect;bg.rectTransform.sizeDelta=r.size*Mathf.Max(size.x/r.width,size.y/r.height);
                UiFactory.FullScreen("Shade",host,new Color(.01f,.03f,.08f,.76f));
                UnityEngine.Events.UnityAction noop=()=>{};
                typeof(UiFactory).Assembly.GetType("SpaceBattle.Game.UI.SettingsScreen").GetMethod("Build").Invoke(null,new object[]{host,layout,data,p,null,null,null,name=="Match"?null:noop,name=="Match"?null:noop,noop});
                if(style!=ShipArtStyle.Classic){
                    var surface=typeof(UiFactory).Assembly.GetType("SpaceBattle.Game.UI.MenuSkin").GetMethod("Surface");
                    foreach(var img in go.GetComponentsInChildren<Image>()){
                        if(img.sprite!=null && (img.sprite.name=="Classic.Panel"||img.sprite.name=="Classic.Active"))
                            img.sprite=(Sprite)surface.Invoke(null,new object[]{style,img.sprite.name=="Classic.Panel"?MenuSprite.Panel:MenuSprite.Active,null});
                    }
                }
                Canvas.ForceUpdateCanvases();cam.Render();
                RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
                Directory.CreateDirectory("Temp/LeagueCheck");
                File.WriteAllBytes("Temp/LeagueCheck/Settings"+name+(wide?"W":"P")+".png",tex.EncodeToPNG());
                cam.targetTexture=null;
            }finally{
                RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
