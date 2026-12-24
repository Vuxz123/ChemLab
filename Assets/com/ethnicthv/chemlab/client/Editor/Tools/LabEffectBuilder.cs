using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Collects the sounds and materials of the effects. A sound file with the same name replaces the old sound.
    /// </summary>
    public static class LabEffectBuilder
    {
        private const string Folder = "Assets/com/ethnicthv/assets/";
        private const string SoundFolder = Folder + "sound/";
        private const string AssetPath = Folder + "Resources/" + EffectAssets.Name + ".asset";

        [MenuItem("Tools/Chemlab/Build Lab Effects")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)!);
            var assets = AssetDatabase.LoadAssetAtPath<EffectAssets>(AssetPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<EffectAssets>();
                AssetDatabase.CreateAsset(assets, AssetPath);
            }

            assets.cloud = LabMaterials.Save("LabCloud", "Chemlab/LabParticle", Color.white);
            assets.bubble = LabMaterials.Save("LabBubble", "Chemlab/LabParticle", Color.white);
            assets.bubble.SetFloat("_Ring", 1);
            assets.highlightMask = LabMaterials.Save("LabHighlightMask", "Chemlab/LabHighlightMask", Color.white);
            assets.highlightOutline = LabMaterials.Save("LabHighlightOutline", "Chemlab/LabHighlightOutline", Color.white);
            foreach (var field in typeof(EffectAssets).GetFields().Where(field => field.FieldType == typeof(AudioClip)))
                field.SetValue(assets, LoadSound(char.ToUpper(field.Name[0]) + field.Name[1..]));
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        private static AudioClip LoadSound(string name)
        {
            var path = SoundFolder + name + ".wav";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new FileNotFoundException("There is no sound with this name", path);
            var settings = importer.defaultSampleSettings;
            //Note: other formats leave a gap where a sound starts again
            if (settings.compressionFormat != AudioCompressionFormat.ADPCM || !importer.forceToMono)
            {
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
