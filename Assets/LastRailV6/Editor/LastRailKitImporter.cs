// Adapted from ProductionKit/Tools/LastRailKitImporter.cs.txt for Unity 6000.3.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class LastRailKitImporter
{
    [Serializable] private class Manifest { public string version; public Entry[] assets; }
    [Serializable] private class Entry { public string path, type; public float ppu, fps; public float[] pivot; public bool loop; public SpriteEntry[] sprites; }
    [Serializable] private class SpriteEntry { public string name; }
    private const string Target = "Assets/LastRailV6/ProductionKit";

    [MenuItem("LAST RAIL/V6/Import Production Kit")]
    public static void Import()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Sal de Play Mode.");
        string project = Path.GetDirectoryName(Application.dataPath);
        string root = new[] { Path.Combine(project,"ProductionKit"), Path.Combine(project,"LAST_RAIL_V6_PRODUCTION_KIT","ProductionKit") }
            .FirstOrDefault(p => File.Exists(Path.Combine(p,"manifest.json"))) ?? throw new DirectoryNotFoundException("ProductionKit no encontrado.");
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(root,"manifest.json")));
        if (manifest.version != "6.0-kit-01" || manifest.assets == null) throw new InvalidDataException("Manifiesto no reconocido.");
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var textures = new Dictionary<string, Entry>();
        var clips = new List<(string dest, string folder, Entry entry)>();
        foreach (var entry in manifest.assets)
        {
            var relative = Path.ChangeExtension(entry.path, null);
            if (!relative.StartsWith("Art/",StringComparison.Ordinal) || relative.Contains("..") || relative.Contains('\\') || relative.Contains(':') || entry.ppu <= 0 || entry.pivot?.Length != 2 || entry.sprites?.Length < 1)
                throw new InvalidDataException(entry.path);
            relative = relative.Substring(4);
            string folder = Target + "/Sprites/" + relative;
            foreach (var sprite in entry.sprites)
            {
                if (string.IsNullOrEmpty(sprite.name) || sprite.name != Path.GetFileName(sprite.name) || sprite.name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidDataException("Nombre de sprite inválido");
                string dest = folder + "/" + sprite.name + ".png";
                files.Add(dest, Path.Combine(root,"Singles",relative,sprite.name + ".png"));
                textures.Add(dest, entry);
            }
            if (entry.type == "animation")
            {
                if (entry.fps <= 0) throw new InvalidDataException(entry.path);
                clips.Add((Target + "/Clips/" + relative + ".anim",folder,entry));
            }
        }
        foreach (var wav in Directory.GetFiles(Path.Combine(root,"Audio"),"*.wav")) files.Add(Target + "/Audio/" + Path.GetFileName(wav),wav);
        // Complete preflight before writing anything. Never replace a changed image or WAV.
        foreach (var file in files)
        {
            if (!File.Exists(file.Value)) throw new FileNotFoundException(file.Value);
            if (File.Exists(file.Key) && !File.ReadAllBytes(file.Key).SequenceEqual(File.ReadAllBytes(file.Value)))
                throw new IOException("Asset existente distinto; se conserva: " + file.Key);
        }
        foreach (var file in files)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file.Key));
            if (!File.Exists(file.Key)) File.Copy(file.Value,file.Key);
        }
        foreach (var clip in clips) Directory.CreateDirectory(Path.GetDirectoryName(clip.dest));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        int reimported = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var (path, entry) in textures)
            {
                var ti = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidDataException(path);
                var settings = new TextureImporterSettings(); ti.ReadTextureSettings(settings);
                var pivot = new Vector2(entry.pivot[0],entry.pivot[1]);
                if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
                    ti.spritePixelsPerUnit == entry.ppu && ti.filterMode == FilterMode.Point && !ti.mipmapEnabled &&
                    ti.textureCompression == TextureImporterCompression.Uncompressed && ti.alphaIsTransparency && ti.wrapMode == TextureWrapMode.Clamp &&
                    settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot && settings.spriteMeshType == SpriteMeshType.FullRect) continue;
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = entry.ppu; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp;
                ti.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(settings); ti.SaveAndReimport(); reimported++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var (dest, folder, entry) in clips)
        {
            if (File.Exists(dest)) continue;
            var clip = new AnimationClip { frameRate = entry.fps };
            var keys = entry.sprites.Select((sprite,i) => new ObjectReferenceKeyframe { time=i/entry.fps, value=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"/"+sprite.name+".png") }).ToList();
            if (keys.Any(k => k.value == null)) throw new InvalidDataException(dest);
            keys.Add(new ObjectReferenceKeyframe { time=keys.Count/entry.fps, value=keys[entry.loop ? 0 : keys.Count-1].value });
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = entry.loop; AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,dest);
        }
        AssetDatabase.SaveAssets();
        if (textures.Keys.Any(p => !AssetDatabase.LoadAssetAtPath<Sprite>(p)) || clips.Any(c => !AssetDatabase.LoadAssetAtPath<AnimationClip>(c.dest)) ||
            files.Keys.Where(p => p.EndsWith(".wav",StringComparison.OrdinalIgnoreCase)).Any(p => !AssetDatabase.LoadAssetAtPath<AudioClip>(p)))
            throw new InvalidDataException("La verificación de assets de Unity falló.");
        Debug.Log($"Production Kit: {textures.Count} sprites, {clips.Count} clips, {files.Count-textures.Count} WAV; {reimported} texturas configuradas. Sin atlas duplicados ni edición de escenas.");
    }
}
