#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Character;
using AbyssHunter.Combat;
using AbyssHunter.Enemy;
using AbyssHunter.Inventory;
using AbyssHunter.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class PresentationVerification : MonoBehaviour
{
    private Keyboard keyboard;
    private Mouse mouse;
    private readonly List<string> checks=new();
    private int errors;
    private GamePresentation UI => GamePresentation.Current;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(!File.Exists("Logs/run-presentation-verification.flag")) return;
        File.Delete("Logs/run-presentation-verification.flag");
        var obj=new GameObject("Presentation verification").AddComponent<PresentationVerification>();
        DontDestroyOnLoad(obj);
    }
    private void Awake()
    {
        keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        Application.runInBackground=true;
        Application.logMessageReceived+=OnLog;
    }
    private void OnLog(string text,string stack,LogType type)
    {if(type==LogType.Error || type==LogType.Exception) {errors++; Check(false,text+"\n"+stack);}}
    private void Check(bool passed,string message)
    {checks.Add((passed?"PASS | ":"FAIL | ")+message);File.WriteAllLines("Logs/presentation-verification.txt",checks);}
    private IEnumerator Press(Key key)
    {
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return new WaitForSecondsRealtime(.08f);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSecondsRealtime(.08f);
    }
    private Button FindButton(string name) => FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name==name && b.IsActive() && b.GetComponentInParent<Canvas>().enabled);
    private IEnumerator Click(string name)
    {
        mouse.MakeCurrent();
        var button=FindButton(name);Check(button!=null,"Button exists: "+name);if(button==null)yield break;
        // The editor's physical pointer can update the UI's shared mouse pointer while a
        // synthetic press is held. Scope this click to the fixture devices across frames.
        var module = (UnityEngine.InputSystem.UI.InputSystemUIInputModule)EventSystem.current.currentInputModule;
        var actions = module.actionsAsset;
        var previousDevices = actions.devices;
        actions.devices = new InputDevice[] { keyboard, mouse };
        try
        {
            Vector2 position=RectTransformUtility.WorldToScreenPoint(null,button.transform.TransformPoint(((RectTransform)button.transform).rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=position});yield return new WaitForSecondsRealtime(.2f);
        }
        finally { actions.devices = previousDevices; }
    }
    private IEnumerator Start()
    {
        Directory.CreateDirectory("Logs/presentation-review");
        yield return new WaitForSecondsRealtime(.5f);
        Check(UI!=null && UI.State==GamePresentation.ScreenState.Menu,"Menu bootstraps with one presentation owner.");
        var menuColor=Camera.main.backgroundColor;
        Check(Camera.main.clearFlags==CameraClearFlags.SolidColor && Mathf.Max(menuColor.r,Mathf.Max(menuColor.g,menuColor.b))<.2f,"Menu fade uses a dark backdrop without exposing the default skybox.");
        float fadeDeadline=Time.realtimeSinceStartup+2;
        var menuFade=UI.GetComponentInChildren<CanvasGroup>();
        while(menuFade!=null && menuFade.alpha<.99f && Time.realtimeSinceStartup<fadeDeadline) yield return null;
        InspectChinese("01-menu");
        yield return VerifySoundSettings();
        yield return Click("Controls");
        Check(FindButton("Close")!=null,"Instructions modal opens via pointer click.");
        var menuGuide=UI.GetComponentsInChildren<Text>().Single(t=>t.name=="Weapon guide").text;
        Check(menuGuide.Contains("重斩") && menuGuide.Contains("重斧") && menuGuide.Contains("轻弩"),"Menu handbook explains all departure weapons.");
        InspectChinese("02-controls");
        yield return Press(Key.Escape);
        Check(FindButton("Close")==null,"Escape closes instructions.");
        yield return Click("BeginRun");
        yield return Click("Level sunken-ruins");
        Check(UI.State == GamePresentation.ScreenState.WeaponSelect && GamePresentation.BlocksGameplay, "Departure requires a weapon choice.");
        InspectChinese("02-weapons");
        yield return Click("WeaponBack");
        Check(UI.State == GamePresentation.ScreenState.LevelSelect, "Backing out returns to level selection.");
        yield return Click("Level sunken-ruins");
        yield return Click("Equip Axe");
        yield return new WaitForSecondsRealtime(.5f);
        Check(UI.State==GamePresentation.ScreenState.Intro && Time.timeScale==0 && GamePresentation.BlocksGameplay,"Opening pauses world and blocks player input.");
        InspectChinese("03-opening");
        var player=FindFirstObjectByType<PlayerMovement>();var health=player.GetComponent<Health>();
        Check(Camera.main.transform.position.y>player.transform.position.y+5,"Opening camera snaps to its gameplay framing.");
        yield return new WaitForSecondsRealtime(3.1f);
        Check(UI.State==GamePresentation.ScreenState.Playing && !GamePresentation.BlocksGameplay,"Countdown enters gameplay.");
        yield return Press(Key.Q);
        Check(player.GetComponent<PlayerMeleeAttack>().UsesAxe, "Chosen axe is equipped and Q cannot change it.");
        InspectChinese("04-hud");
        int attacks=0;player.GetComponent<PlayerMeleeAttack>().Attacked+=()=>attacks++;
        var position=player.transform.position;yield return Press(Key.D);
        Check(Vector3.Distance(position,player.transform.position)>.1f,"Gameplay movement still works.");
        yield return Press(Key.Escape);
        Check(UI.State==GamePresentation.ScreenState.Paused && Time.timeScale==0,"Escape opens pause and stops time.");
        InspectChinese("05-pause");
        position=player.transform.position;int before=attacks;float time=UI.RunSeconds;
        yield return Click("Sound settings");
        yield return Press(Key.W);yield return Press(Key.I);
        Check(UI.State==GamePresentation.ScreenState.SoundSettings && GamePresentation.BlocksGameplay &&
            Time.timeScale==0 && UI.RunSeconds==time && player.transform.position==position,
            "Sound settings keep the expedition paused and block controls.");
        yield return Press(Key.Escape);
        Check(UI.State==GamePresentation.ScreenState.Paused && Time.timeScale==0,"Closing sound settings returns to pause.");
        yield return Click("Pause handbook");
        var equippedGuide=UI.GetComponentsInChildren<Text>().Single(t=>t.name=="Weapon guide").text;
        Check(UI.State==GamePresentation.ScreenState.Handbook && equippedGuide.StartsWith("重斧") && !equippedGuide.Contains("猎剑"),"Pause handbook shows the equipped axe.");
        InspectChinese("05-handbook");
        yield return Press(Key.I);yield return Press(Key.W);yield return Press(Key.M);
        Check(UI.State==GamePresentation.ScreenState.Handbook && GamePresentation.BlocksGameplay &&
            Vector3.Distance(position,player.transform.position)<.001f && Time.timeScale==0 && UI.RunSeconds==time,"Handbook blocks gameplay and pause shortcuts.");
        yield return Click("Close");
        Check(UI.State==GamePresentation.ScreenState.Paused && Time.timeScale==0,"Handbook back button returns to pause.");
        yield return Click("Pause handbook");yield return Press(Key.Escape);
        Check(UI.State==GamePresentation.ScreenState.Paused && Time.timeScale==0,"Escape from handbook returns to pause.");
        yield return Press(Key.W);yield return Press(Key.Space);
        InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=new Vector2(60,200)});yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(60,200)});yield return new WaitForSecondsRealtime(.2f);
        Check(Vector3.Distance(position,player.transform.position)<.001f && attacks==before && UI.RunSeconds==time,"Pause prevents movement, dodge, attack and run timer advancement.");
        yield return Click("Resume");
        Check(UI.State==GamePresentation.ScreenState.Playing && Time.timeScale>0,"Resume button restores gameplay.");
        yield return Press(Key.I);
        Check(UI.State==GamePresentation.ScreenState.Inventory && Time.timeScale==0,"Inventory pauses world.");
        // Explicit test fixture only; never part of the public demo capture.
        health.TakeDamage(30);
        var inventory=player.GetComponent<PlayerInventory>();
        var potion=AssetDatabase.LoadAssetAtPath<HealingItemData>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:HealingItemData")[0]));
        inventory.TryAdd(potion,1,out _);UI.ShowInventory();
        var labels=UI.GetComponentsInChildren<Text>(true);
        var hpText=labels.Single(t=>t.name=="Health value");
        var lootText=labels.Single(t=>t.name=="Loot");
        Check(hpText.text=="70 / 100" && lootText.text.EndsWith("药水  01"),"HUD reflects damage and pickup during pause.");
        InspectChinese("06-inventory");
        yield return Click("Slot 0");
        Check(hpText.text=="100 / 100" && lootText.text.EndsWith("药水  00"),"HUD reflects potion use and healing during pause.");
        Check(health.CurrentHealth==100 && inventory.GetTotalQuantity(potion)==0,"Potion button consumes one potion and restores health.");
        yield return Press(Key.I);
        Check(UI.State==GamePresentation.ScreenState.Playing,"I closes inventory and resumes.");
        health.SetInvulnerable(true);
        float deadline=Time.realtimeSinceStartup+40;
        while(UI.State!=GamePresentation.ScreenState.Result && Time.realtimeSinceStartup<deadline)
        {
            AbyssHunter.World.ExpeditionTestDriver.Advance(player);
            foreach(var enemy in FindObjectsByType<PooledEnemy>(FindObjectsSortMode.None)) enemy.GetComponent<Health>().TakeDamage(1000);
            yield return new WaitForSecondsRealtime(.1f);
        }
        Check(UI.State==GamePresentation.ScreenState.Result && UI.DefeatedCount==6 && MatchResult.HasEnded && Time.timeScale==0,"Controlled wave fixture reaches victory, counts 6 defeats and freezes result.");
        yield return new WaitForSecondsRealtime(.5f);InspectChinese("07-victory");
        yield return Click("Retry");yield return new WaitForSecondsRealtime(.5f);
        Check(UI.State==GamePresentation.ScreenState.Intro && UI.DefeatedCount==0 && !MatchResult.HasEnded,"Retry button creates a fresh run with reset statistics.");
        yield return new WaitForSecondsRealtime(3.1f);
        health=FindFirstObjectByType<PlayerMovement>().GetComponent<Health>();health.TakeDamage(1000);
        yield return new WaitForSecondsRealtime(1);
        Check(UI.State==GamePresentation.ScreenState.Result && health.IsDead && Time.timeScale==0,"Controlled lethal damage reaches defeat result.");
        InspectChinese("08-defeat");
        yield return Press(Key.F9);
        Check(health.IsDead && MatchResult.HasEnded,"Checkpoint input cannot revive an ended match.");
        var expectedReturn = PlayFabAuthentication.Instance.IsSignedIn ? GamePresentation.ScreenState.LevelSelect : GamePresentation.ScreenState.Menu;
        yield return Click("Menu");yield return new WaitForSecondsRealtime(.5f);
        Check(UI.State==expectedReturn && Time.timeScale==1 &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="MainMenu",
            "Result menu button restores the account-appropriate screen and normal time.");
        Check(errors==0,"No runtime errors or exceptions.");
        checks.Add("DONE | Presentation interaction verification complete.");File.WriteAllLines("Logs/presentation-verification.txt",checks);
        InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
        EditorApplication.isPlaying=false;
    }
    private void OnDestroy()=>Application.logMessageReceived-=OnLog;

    private IEnumerator VerifySoundSettings()
    {
        const string pref = GamePresentation.MasterVolumeKey;
        bool existed = PlayerPrefs.HasKey(pref);
        int original = PlayerPrefs.GetInt(pref);
        float previousVolume = AudioListener.volume;
        try
        {
            AudioListener.volume = 1f;
            yield return Click("Sound settings");
            Check(UI.State==GamePresentation.ScreenState.SoundSettings && !FindButton("Volume up").interactable,
                "Master volume starts at its upper limit.");
            for (int i=0;i<10;i++) yield return Click("Volume down");
            var value=UI.GetComponentsInChildren<Text>().Single(t=>t.name=="Volume value");
            Check(AudioListener.volume==0 && !FindButton("Volume down").interactable && value.text=="静音",
                "Minimum master volume mutes the listener and disables lowering.");
            yield return Click("Volume up");
            Check(Mathf.Approximately(AudioListener.volume,.1f) && value.text=="10%" && PlayerPrefs.GetInt(pref)==1,
                "Raising from mute applies ten percent and saves the level.");
            InspectChinese("02-sound");
            yield return Click("Close");
            Check(UI.State==GamePresentation.ScreenState.Menu,"Closing sound settings returns to the main menu.");
        }
        finally
        {
            if (existed) PlayerPrefs.SetInt(pref,original);
            else PlayerPrefs.DeleteKey(pref);
            PlayerPrefs.Save();
            AudioListener.volume=previousVolume;
        }
    }

    private void InspectChinese(string screen)
    {
        Canvas.ForceUpdateCanvases();
        var labels=UI.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).ToArray();
        var missing=labels.SelectMany(t=>t.text.Where(c=>c>='\u4e00'&&c<='\u9fff'&&!t.font.HasCharacter(c))).Distinct().ToArray();
        Check(labels.All(t=>t.font==GameFont.Chinese)&&missing.Length==0,screen+": bundled Chinese font covers all visible characters: "+new string(missing));
        var english=labels.Where(t=>System.Text.RegularExpressions.Regex.IsMatch(t.text.Replace("WASD","").Replace("Esc",""),"[a-zA-Z]{2,}")).Select(t=>t.text).ToArray();
        Check(english.Length==0,screen+": no untranslated English copy: "+string.Join(" / ",english));
        var clipped=labels.Where(t=>!string.IsNullOrWhiteSpace(t.text)
                && (t.preferredHeight>t.rectTransform.rect.height+1 || t.cachedTextGenerator.characterCountVisible==0))
            .Select(t=>$"{t.name} ({t.preferredHeight:F1}/{t.rectTransform.rect.height:F1})").ToArray();
        Check(clipped.Length==0,screen+": translated text fits its layout: "+string.Join(" / ",clipped));
        ScreenCapture.CaptureScreenshot("Logs/presentation-review/chinese-"+screen+".png");
    }
}
#endif
