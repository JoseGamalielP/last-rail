using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using LastRailV6.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad] public static class Marco702Probe
{
    const string Key="Marco702Probe", FileName="Verificacion_V702/playmode.tsv";
    static readonly HashSet<string> seen=new();
    static int phase,frame; static float start,freeze; static double paused; static Keyboard keys;
    static Marco702Probe(){EditorApplication.update+=Tick;InputSystem.onBeforeUpdate+=Feed;}
    static void Feed(){if(keys==null||InputState.currentUpdateType!=InputUpdateType.Dynamic)return;keys.MakeCurrent();InputSystem.QueueStateEvent(keys,phase switch{8=>new KeyboardState(UnityEngine.InputSystem.Key.A),9=>new KeyboardState(UnityEngine.InputSystem.Key.D),10=>new KeyboardState(UnityEngine.InputSystem.Key.G),21=>new KeyboardState(UnityEngine.InputSystem.Key.E),22=>new KeyboardState(UnityEngine.InputSystem.Key.F),_=>new KeyboardState()});}
    public static void Run(){if(!Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(),"-lr34QA")<0)throw new Exception("QA only");File.WriteAllText(FileName,"fase\tevento\n");EditorSceneManager.OpenScene("Assets/Scenes/EstacionDelMercado.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
    static void Set(object o,string f,object value)=>o.GetType().GetField(f,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);
    static void Reload(ExpeditionRangedAttack g)=>g.GetType().GetMethod("StartReload",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(g,new object[]{Time.time});
    static void Check(bool b,string s){if(!b)throw new Exception(s);File.AppendAllText(FileName,phase+"\t"+s+" OK\n");}
    static void Tick(){if(!SessionState.GetBool(Key,false)||!Application.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
        try{var p=UnityEngine.Object.FindFirstObjectByType<PlayerController>();if(Time.time>25)throw new Exception($"timeout fase={phase} control={p?.ControlEnabled} tecla={keys?.aKey.isPressed} foco={Application.isFocused} dirección={p?.FacingDirection} vx={p?.GetComponent<Rigidbody2D>().linearVelocity.x}");if(!p || Time.time<1)return;
            Time.captureFramerate=60;var g=p.GetComponent<ExpeditionRangedAttack>();var inv=p.GetComponent<ExpeditionInventory>().State;var sr=p.GetComponent<SpriteRenderer>();var body=p.GetComponent<Rigidbody2D>();
            var visual=p.transform.Find("V7 · representación del actor").GetComponent<SpriteRenderer>();
            if(visual.enabled && visual.sprite && visual.sprite.name.StartsWith("marco_") && seen.Add(visual.sprite.name)){File.AppendAllText(FileName,phase+"\t"+visual.sprite.name+"\n");if(visual.sprite.name.EndsWith("03") || visual.sprite.name.EndsWith("10"))Capture(visual.sprite.name);}
            if(phase==0 && p.IsGrounded){Check(p.GetComponents<Animator>().Length==1 && sr.forceRenderingOff,"Animator único y renderer fuente oculto");int reserve=inv.Count("ammo"),loaded=g.SelectedLoaded;Reload(g);Check(loaded==6 && !g.ReloadActive && !p.DrawnReload && g.SelectedLoaded==loaded && inv.Count("ammo")==reserve,"cargador lleno rechaza recarga sin consumo ni presentación");Set(p,"jumpBufferUntil",Time.time+.12f);start=Time.time;phase++;}
            else if((phase==1||phase==2) && Time.time-start>.35f && p.IsGrounded){var prefix=phase==1?"marco_jump_":"marco_running_jump_";if(!seen.Contains("marco_land_05"))return;for(int i=1;i<=3;i++)Check(seen.Contains(prefix+i.ToString("00")),prefix+i);Check(seen.Contains("marco_fall_02"),"caída dibujada");if(phase==1){Set(p,"motorX",3f);Set(p,"jumpBufferUntil",Time.time+.12f);start=Time.time;phase++;}else{Set(g,"loaded",0);Reload(g);phase++;}}
            else if(phase==3 && g.ReloadFraction>.3f){freeze=g.ReloadFraction;Time.timeScale=0;paused=EditorApplication.timeSinceStartup;phase++;}
            else if(phase==4 && EditorApplication.timeSinceStartup-paused>.25){Check(g.ReloadActive && g.ReloadFraction==freeze,"pausa congela recarga");Time.timeScale=1;phase++;}
            else if(phase==5 && !g.ReloadActive){Check(g.SelectedLoaded==6 && inv.Count("ammo")==0,"una transferencia pistola");Set(g,"shotgun",true);Set(g,"shotgunLoaded",0);inv.TryAdd("shell",2);Reload(g);phase++;}
            else if(phase==6 && !g.ReloadActive){Check(g.SelectedLoaded==2 && inv.Count("shell")==0,"una transferencia escopeta");foreach(var w in new[]{"pistol","shotgun"})for(int i=1;i<=5;i++)Check(seen.Contains("marco_"+w+"_reload_"+i.ToString("00")),w+i);Set(g,"shotgunLoaded",0);Reload(g);Check(!g.ReloadActive,"sin reserva rechazada");inv.TryAdd("shell",2);Reload(g);p.SetControlEnabled(false);phase++;}
            else if(phase==7 && !g.ReloadActive){Check(inv.Count("shell")==2 && g.SelectedLoaded==0,"muerte cancela sin consumir");p.SetControlEnabled(true);keys=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;keys.MakeCurrent();InputSystem.QueueStateEvent(keys,new KeyboardState(KeyCodeLeft()));phase++;}
            else if(phase==8 && body.linearVelocity.x<-.4f){Check(!sr.flipX,"movimiento izquierdo sin espejo");InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.D));phase++;}
            else if(phase==9 && body.linearVelocity.x>.4f){Check(sr.flipX,"movimiento derecho con espejo");Reload(g);InputSystem.QueueStateEvent(keys,new KeyboardState(UnityEngine.InputSystem.Key.G));phase++;}
            else if(phase==10 && g.ReloadFraction>.15f){Check(g.ReloadActive && g.UsingShotgun,"cambio de arma bloqueado durante recarga");phase++;SceneManager.LoadScene("CamposDeTrigo");}
            else if(phase==11 && p.gameObject.scene.name=="CamposDeTrigo"){Check(p.GetComponents<Animator>().Length==1 && p.GetComponent<Animator>().runtimeAnimatorController.name=="Marco702" && (g==null||!g.ReloadActive),"nueva escena sin recarga residual");Set(g,"shotgun",false);Set(g,"loaded",3);Fire(g);phase++;}
            else if(phase==12 && seen.Contains("marco_pistol_shoot_05")){Check(g.SelectedLoaded==2,"un cartucho por disparo pistola");Set(g,"shotgun",true);Set(g,"shotgunLoaded",2);Set(g,"nextShotAt",0f);Fire(g);phase++;}
            else if(phase==13 && seen.Contains("marco_shotgun_shoot_05")){Check(g.SelectedLoaded==1,"un cartucho por disparo escopeta");Station.TakeDamage(1);phase++;}
            else if(phase==14 && seen.Contains("marco_hurt_05")){Set(Station,"stage",1);body.position=UnityEngine.Object.FindFirstObjectByType<SupplyPickup>().transform.position;phase=21;}
            else if(phase==21 && seen.Contains("marco_interact_05")){body.position=(Vector2)UnityEngine.Object.FindFirstObjectByType<EnemyController>().transform.position+Vector2.right*.4f;phase++;}
            else if(phase==22 && seen.Contains("marco_melee_05")){Station.TakeDamage(1000);start=Time.time;phase=15;}
            else if(phase==15 && Time.time-start>1.5f){Check(visual.sprite.name=="marco_death_10" && !p.ControlEnabled,"derrota mantiene último dibujo");Station.SendMessage("Retry");phase++;}
            else if(phase==16 && p.ControlEnabled && p.IsGrounded){Check(visual.sprite.name!="marco_death_10","retry restablece control y sprite");phase++;SceneManager.LoadScene(LastRailCampaign.Scenes[2]);}
            else if(phase>=17 && phase<=19 && p.gameObject.scene.name==LastRailCampaign.Scenes[phase-15] && p.IsGrounded){Check(p.HasDrawnController && visual.enabled,p.gameObject.scene.name);if(++phase==20){SessionState.SetBool(Key,false);EditorApplication.Exit(0);}else SceneManager.LoadScene(LastRailCampaign.Scenes[phase-15]);}
        }catch(Exception e){File.AppendAllText(FileName,e+"\n");SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
    static UnityEngine.InputSystem.Key KeyCodeLeft(){InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;return UnityEngine.InputSystem.Key.A;}
    static CampaignStation Station=>UnityEngine.Object.FindFirstObjectByType<CampaignStation>();
    static void Capture(string name){var cam=Camera.main;if(!cam)return;var rt=RenderTexture.GetTemporary(960,540,24);var old=cam.targetTexture;var active=RenderTexture.active;var img=new Texture2D(960,540,TextureFormat.RGB24,false);try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;img.ReadPixels(new Rect(0,0,960,540),0,0);img.Apply();File.WriteAllBytes("Verificacion_V702/Play_"+name+".jpg",img.EncodeToJPG(88));}finally{cam.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(img);}}
    static void Fire(ExpeditionRangedAttack g)=>g.GetType().GetMethod("Fire",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(g,new object[]{Time.time});
}
