using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace Taito.Gioco.Editor
{
    /// <summary>
    /// Strumento (T24, T30): build Windows a 64 bit normale (non di sviluppo), in una cartella nuova per ogni build
    /// (Builds/Taito_&lt;data e ora&gt;_&lt;commit breve&gt;/Taito.exe), poi riscrive Builds/Gioca.bat, che apre l'ultima.
    /// Dal menu Taito, oppure in batch: -executeMethod Taito.Gioco.Editor.CostruisciBuild.Esegui
    /// Si costruisce solo a modifiche committate; la versione diventa 0.1.0+commit solo durante la build,
    /// poi ProjectSettings torna com'era, anche se la build fallisce. Torna com'era anche Assets/Settings: durante la
    /// build URP vi scrive i suoi dati (filtri delle varianti, profilo dei volumi) e la build dopo troverebbe modifiche.
    /// </summary>
    public static class CostruisciBuild
    {
        public const string NomeEseguibile = "Taito.exe";
        public const string NomeAvvio = "Gioca.bat";

        [MenuItem("Taito/Costruisci la build Windows")]
        public static void Esegui()
        {
            bool riuscita = false;
            try
            {
                riuscita = Costruisci();
            }
            catch (Exception e)
            {
                Debug.LogError("Build: " + e);
            }

            if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(riuscita ? 0 : 1);
        }

        private static bool Costruisci()
        {
            string radice = Path.GetDirectoryName(UnityEngine.Application.dataPath);
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                return Errore("il supporto per le build Windows non e' installato (modulo Windows Build Support in Unity Hub).");

            string modifiche = Git(radice, "status --porcelain --untracked-files=no");
            if (modifiche == null) return Errore("git non risponde: serve per il commit della build.");
            if (modifiche.Trim().Length > 0)
                return Errore("ci sono modifiche non committate; si costruisce solo a modifiche committate:\n" + modifiche);

            string commit = Git(radice, "rev-parse --short HEAD")?.Trim();
            if (string.IsNullOrEmpty(commit)) return Errore("non trovo il commit in corso.");

            string[] scene = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scene.Length == 0) return Errore("nessuna scena nelle impostazioni di build (Taito > Crea scena del quartiere).");

            string builds = Path.Combine(radice, "Builds");
            string nome = $"Taito_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{commit}";
            string cartella = Path.Combine(builds, nome);
            // Mai sopra una build esistente: potrebbe essere aperta.
            if (Directory.Exists(cartella)) return Errore($"la cartella {cartella} esiste gia'.");

            string[] daRimettere = { Path.Combine(radice, "ProjectSettings"), Path.Combine(radice, "Assets", "Settings") };
            Dictionary<string, byte[]>[] prima = daRimettere.Select(Fotografa).ToArray();
            string versione = PlayerSettings.bundleVersion;
            BuildReport rapporto;
            try
            {
                PlayerSettings.bundleVersion = $"{versione}+{commit}";
                rapporto = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scene,
                    locationPathName = Path.Combine(cartella, NomeEseguibile),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    // Normale, non di sviluppo (T30): niente avviso del firewall. "Registra la partita" parte acceso
                    // perche' Gioca.bat passa -partite.
                    options = BuildOptions.None
                });
            }
            finally
            {
                PlayerSettings.bundleVersion = versione;
                AssetDatabase.SaveAssets();
                for (int i = 0; i < daRimettere.Length; i++) Rimetti(daRimettere[i], prima[i]);
                AssetDatabase.Refresh();
            }

            if (rapporto.summary.result != BuildResult.Succeeded)
                return Errore($"build non riuscita ({rapporto.summary.result}, errori {rapporto.summary.totalErrors}); Gioca.bat non cambia.");

            File.WriteAllText(Path.Combine(builds, NomeAvvio), Avvio(nome), new UTF8Encoding(false));
            Debug.Log($"Build: BUILD PRONTA {Path.Combine(cartella, NomeEseguibile)} versione {versione}+{commit}");
            return true;
        }

        /// <summary>
        /// Gioca.bat: apre l'ultima build con il registro nella cartella Partite/ del progetto. Percorsi relativi al .bat
        /// (%~dp0 finisce con la barra), tra virgolette perche' possono avere spazi.
        /// </summary>
        public static string Avvio(string nomeCartella) =>
            "@echo off\r\n" +
            "rem Scritto da Taito > Costruisci la build Windows (T24): apre l'ultima build.\r\n" +
            "rem Le partite registrate vanno nella cartella Partite del progetto.\r\n" +
            $"start \"\" \"%~dp0{nomeCartella}\\{NomeEseguibile}\" {ArgomentiDiAvvio.Partite} \"%~dp0..\\Partite\"\r\n";

        private static Dictionary<string, byte[]> Fotografa(string cartella) =>
            Directory.GetFiles(cartella, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.ReadAllBytes);

        /// <summary>ProjectSettings com'era: i file cambiati tornano uguali, quelli nuovi si tolgono.</summary>
        private static void Rimetti(string cartella, Dictionary<string, byte[]> prima)
        {
            foreach (string file in Directory.GetFiles(cartella, "*", SearchOption.AllDirectories))
            {
                if (!prima.TryGetValue(file, out byte[] contenuto))
                {
                    File.Delete(file);
                    Debug.Log("Build: tolto da ProjectSettings il file nuovo " + file);
                }
                else if (!contenuto.SequenceEqual(File.ReadAllBytes(file)))
                {
                    File.WriteAllBytes(file, contenuto);
                    Debug.Log("Build: rimesso com'era " + file);
                }
            }

            foreach (KeyValuePair<string, byte[]> f in prima)
                if (!File.Exists(f.Key)) File.WriteAllBytes(f.Key, f.Value);
        }

        private static string Git(string cartella, string argomenti)
        {
            try
            {
                var info = new ProcessStartInfo("git", argomenti)
                {
                    WorkingDirectory = cartella,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using Process p = Process.Start(info);
                string uscita = p.StandardOutput.ReadToEnd();
                p.WaitForExit(20000);
                return p.ExitCode == 0 ? uscita : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool Errore(string testo)
        {
            Debug.LogError("Build: " + testo);
            return false;
        }
    }
}
