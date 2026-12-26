using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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
        private const string CartellaInterfaccia = Cartella + "/Interfaccia";

        /// <summary>Sfondo dietro la mappa (T22): verde petrolio scuro, come il bordo della sfumatura della mappa.</summary>
        private static readonly Color Sfondo = new Color(0x1D / 255f, 0x47 / 255f, 0x44 / 255f);

        [MenuItem("Taito/Crea scena del quartiere")]
        public static void Esegui()
        {
            if (!AssetDatabase.IsValidFolder(CartellaMateriali)) AssetDatabase.CreateFolder(Cartella, "Materiali");
            Material blocco = Materiale("Blocco", 0.2f);
            Material pedina = Materiale("Pedina", 0.4f);
            Material piatto = Materiale("Piatto", 0f, "Universal Render Pipeline/Unlit");
            PanelSettings pannello = Pannello();
            var schermo = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(CartellaInterfaccia + "/Schermo.uxml");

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

            var gioco = new GameObject("Gioco", typeof(Mappa), typeof(Avvio), typeof(UIDocument), typeof(Selezione), typeof(Interfaccia));
            var documento = gioco.GetComponent<UIDocument>();
            documento.panelSettings = pannello;
            documento.visualTreeAsset = schermo;

            // UI Toolkit riceve mouse e tastiera dal nuovo Input System. Senza comandi assegnati il modulo
            // prende quelli predefiniti all'avvio (OnEnable): cosi' la scena non ne contiene una copia.
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var avvio = new SerializedObject(gioco.GetComponent<Avvio>());
            avvio.FindProperty("_bloccoMateriale").objectReferenceValue = blocco;
            avvio.FindProperty("_pedinaMateriale").objectReferenceValue = pedina;
            avvio.FindProperty("_piattoMateriale").objectReferenceValue = piatto;
            avvio.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scena, PercorsoScena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PercorsoScena, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Taito: scena creata in {PercorsoScena}");
        }

        /// <summary>
        /// Tema predefinito di Unity e PanelSettings: scala con lo schermo, riferimento 1920x1080, sull'altezza.
        /// Cosi' i testi restano leggibili a 1600x900 e a 1920x1080.
        /// </summary>
        private static PanelSettings Pannello()
        {
            string percorsoTema = CartellaInterfaccia + "/Tema.tss";
            if (!File.Exists(percorsoTema))
            {
                File.WriteAllText(percorsoTema, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(percorsoTema);
            }

            string percorso = CartellaInterfaccia + "/Pannello.asset";
            var pannello = AssetDatabase.LoadAssetAtPath<PanelSettings>(percorso);
            if (pannello == null)
            {
                pannello = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(pannello, percorso);
            }

            pannello.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(percorsoTema);
            pannello.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            pannello.referenceResolution = new Vector2Int(1920, 1080);
            pannello.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            pannello.match = 1f;
            EditorUtility.SetDirty(pannello);
            return pannello;
        }

        /// <summary>
        /// URP Lit bianco: il colore lo da' la mappa a ogni oggetto. "Piatto" e' URP Unlit (T22): colore pieno senza
        /// luce ne' ombre, per il contorno dei divisi.
        /// </summary>
        private static Material Materiale(string nome, float levigatezza, string nomeShader = "Universal Render Pipeline/Lit")
        {
            string percorso = $"{CartellaMateriali}/{nome}.mat";
            var materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (materiale == null)
            {
                Shader shader = Shader.Find(nomeShader);
                materiale = new Material(shader) { name = nome };
                AssetDatabase.CreateAsset(materiale, percorso);
            }

            materiale.SetColor("_BaseColor", Color.white);
            if (materiale.HasProperty("_Smoothness")) materiale.SetFloat("_Smoothness", levigatezza);
            EditorUtility.SetDirty(materiale);
            return materiale;
        }
    }
}
