using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class Marco702Import
{
    const string Root="Assets/LastRailV702/Characters/Marco/";
    [MenuItem("Tools/LAST RAIL/V7.0.2/Actualizar clips y Animator de Marco")]
    public static void Run()
        => Build(false);
    public static void UpdateWalk() => Build(true);
    public static void Integral() => Build(false);
    private static void Build(bool walkOnly)
    {
        Directory.CreateDirectory(Root+"Animations");
        Directory.CreateDirectory(Root+"Controllers/Resources");
        AssetDatabase.Refresh();
        string dest=Root+"Controllers/Resources/Marco702.controller";
        if(!File.Exists(dest) && !AssetDatabase.CopyAsset("Assets/Level1/Animations/Marco.controller",dest))throw new IOException(dest);
        var machine=AssetDatabase.LoadAssetAtPath<AnimatorController>(dest).layers[0].stateMachine;
        var selected=File.ReadAllLines(Root+"Animations/Integral.csv").Select(l=>l.Split(',')).ToDictionary(a=>a[0],a=>a.Skip(1).Select(id=>Root+"Sprites/Integral/"+id+".png").ToArray());
        foreach(string name in new[]{"Walk","Run","Brake","Melee","Interact","CombatStance","Crouch","Death"}.Concat(selected.Keys))
        {
            if(walkOnly && name!="Walk")continue;
            var files=selected.TryGetValue(name,out var list)?list:Directory.GetFiles(Root+"Sprites/"+(name=="Walk"?"WalkSeleccion":name),"*.png").OrderBy(s=>s).ToArray();
            var frames=files.Select(file=>{
                var path=file.Replace('\\','/');var t=(TextureImporter)AssetImporter.GetAtPath(path);
                t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.filterMode=FilterMode.Point;t.textureCompression=TextureImporterCompression.Uncompressed;t.mipmapEnabled=false;t.alphaIsTransparency=true;t.spritePixelsPerUnit=125.6f;
                var settings=new TextureImporterSettings();t.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,5f/180f);settings.spriteMeshType=SpriteMeshType.FullRect;t.SetTextureSettings(settings);t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }).ToArray();
            string clipPath=Root+"Animations/Marco_"+name+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}
            clip.frameRate=name switch {"Idle"=>4,"Walk" or "Fall" or "Interact" or "Death"=>8,"Run" or "Melee" or "PistolShoot" or "ShotgunShoot" or "Hurt" or "RunningJump"=>12,"Jump" or "Brake" or "Land"=>10,_=>5};
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i/clip.frameRate,value=s}).ToArray());
            if(name.StartsWith("Walk") && name!="Walk"){clip.frameRate=10;AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i/10f,value=s}).ToArray());}
            var options=AnimationUtility.GetAnimationClipSettings(clip);options.loopTime=name.StartsWith("Idle")||name.StartsWith("Walk")||name=="Run";AnimationUtility.SetAnimationClipSettings(clip,options);
            var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==name)??machine.AddState(name);
            state.motion=clip;state.speed=options.loopTime?1:0;EditorUtility.SetDirty(state);
            Debug.Log($"Marco702 {name}: {frames.Length} sprites, {clip.length}s");
        }
        AssetDatabase.SaveAssets();
    }
}
