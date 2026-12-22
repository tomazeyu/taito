using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Taito.Gioco.Editor
{
    /// <summary>
    /// Strumento: crea (o rifa') la scena del quartiere, i due materiali e la scena nelle impostazioni di build.
    /// Dal menu Taito, oppure in batch: -executeMethod Taito.Gioco.Editor.CreaScena.Esegui
    /// </summary>
    public static class CreaScena
    {
        private const string Cartella = "Assets/Taito/Gioco";
        private const string CartellaMateriali = Cartella + "/Materiali";
        public const string PercorsoScena = Cartella + "/Quartiere.unity";

        /// <summary>Sfondo dietro la mappa: quasi nero, caldo come le strade.</summary>
        private static readonly Color Sfondo = new Color(0x1C / 255f, 0x19 / 255f, 0x17 / 255f);

        [MenuItem("Taito/Crea scena del quartiere")]
        public static void Esegui()
        {
            if (!AssetDatabase.IsValidFolder(CartellaMateriali)) AssetDatabase.CreateFolder(Cartella, "Materiali");
            Material blocco = Materiale("Blocco", 0.2f);
            Material pedina = Materiale("Pedina", 0.4f);

            Scene scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);

            var telecamera = new GameObject("Telecamera", typeof(Camera), typeof(Telecamera));
            telecamera.tag = "MainCamera";
            var camera = telecamera.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Telecamera.ZoomIniziale;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sfondo;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            var luce = new GameObject("Luce", typeof(Light));
            var l = luce.GetComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;
            luce.transform.rotation = Quaternion.Euler(50f, 20f, 0f);

            var gioco = new GameObject("Gioco", typeof(Mappa), typeof(Avvio), typeof(InterfacciaProvvisoria));
            var avvio = new SerializedObject(gioco.GetComponent<Avvio>());
            avvio.FindProperty("_bloccoMateriale").objectReferenceValue = blocco;
            avvio.FindProperty("_pedinaMateriale").objectReferenceValue = pedina;
            avvio.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scena, PercorsoScena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PercorsoScena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Taito: scena creata in {PercorsoScena}");
        }

        /// <summary>URP Lit bianco: il colore lo da' la mappa a ogni oggetto.</summary>
        private static Material Materiale(string nome, float levigatezza)
        {
            string percorso = $"{CartellaMateriali}/{nome}.mat";
            var materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (materiale == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                materiale = new Material(shader) { name = nome };
                AssetDatabase.CreateAsset(materiale, percorso);
            }

            materiale.SetColor("_BaseColor", Color.white);
            materiale.SetFloat("_Smoothness", levigatezza);
            EditorUtility.SetDirty(materiale);
            return materiale;
        }
    }
}
