using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// WORKAROUND fino al passo 5: menu, barra del tempo, finestra degli eventi e fine partita fatti con IMGUI
    /// (OnGUI), senza file di risorse. Le scelte degli eventi mostrano il nome del codice: le frasi arrivano
    /// con l'interfaccia vera in UI Toolkit, che sostituira' questa classe.
    /// </summary>
    [RequireComponent(typeof(Avvio))]
    public sealed class InterfacciaProvvisoria : MonoBehaviour
    {
        /// <summary>Altezza di riferimento: sopra, l'interfaccia si ingrandisce per restare leggibile.</summary>
        private const float AltezzaDiRiferimento = 900f;

        private static readonly string[] NomiRivali = { "Banda del mercato", "Attivista rivale", "A caso" };
        private static readonly string[] NomiDifficolta = { "Facile (8)", "Normale (10)", "Difficile (12)" };

        private Avvio _avvio;
        private Camera _camera;
        private string _seme;
        private string _rifiuto;
        /// <summary>Fondo pieno dei pannelli: la mappa non deve trasparire sotto il testo.</summary>
        private static readonly Color Fondo = new Color(0.11f, 0.10f, 0.09f, 1f);

        private GUIStyle _titolo, _etichettaIsolato, _pannello;

        private void Awake()
        {
            _avvio = GetComponent<Avvio>();
        }

        private void OnGUI()
        {
            Stili();
            float scala = Mathf.Max(1f, Screen.height / AltezzaDiRiferimento);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scala, scala, 1f));
            float larghezza = Screen.width / scala, altezza = Screen.height / scala;

            switch (_avvio.Fase)
            {
                case FaseGioco.Menu:
                    Menu(larghezza, altezza);
                    break;
                case FaseGioco.InPartita:
                case FaseGioco.Fine:
                    NumeriIsolati(scala);
                    Barra(larghezza);
                    Finestre(larghezza, altezza);
                    break;
            }
        }

        private void Menu(float larghezza, float altezza)
        {
            _seme ??= _avvio.Seme.ToString();
            var area = new Rect((larghezza - 420f) / 2f, (altezza - 330f) / 2f, 420f, 330f);
            Pannello(area);
            GUILayout.Label("Taitō — il quartiere", _titolo);
            GUILayout.Space(8);

            GUILayout.Label("Rivale");
            _avvio.Rivale = (TipoRivale)GUILayout.Toolbar((int)_avvio.Rivale, NomiRivali);

            GUILayout.Label("Durata (settimane)");
            int durata = System.Array.IndexOf(Avvio.Durate, _avvio.Durata);
            durata = GUILayout.Toolbar(durata, new[] { "26", "39", "52", "78" });
            _avvio.Durata = Avvio.Durate[durata];

            GUILayout.Label("Difficoltà (mezze giornate del rivale)");
            int difficolta = System.Array.IndexOf(Avvio.TempiDelRivale, _avvio.TempoRivale);
            difficolta = GUILayout.Toolbar(difficolta, NomiDifficolta);
            _avvio.TempoRivale = Avvio.TempiDelRivale[difficolta];

            GUILayout.Label("Seme");
            _seme = GUILayout.TextField(_seme, 9);
            bool valido = int.TryParse(_seme, out int seme);

            GUILayout.Space(10);
            GUI.enabled = valido;
            if (GUILayout.Button("Inizia", GUILayout.Height(32)))
            {
                _avvio.Seme = seme;
                _rifiuto = null;
                _avvio.Inizia();
            }

            GUI.enabled = true;
            if (!valido) GUILayout.Label("Il seme deve essere un numero intero.");
            GUILayout.EndArea();
        }

        /// <summary>In alto: settimana, quanto manca allo scatto, velocita', isolati tenuti, tasti.</summary>
        private void Barra(float larghezza)
        {
            Partita partita = _avvio.Partita;
            Orologio orologio = _avvio.Orologio;

            Pannello(new Rect(8f, 8f, larghezza - 16f, 60f));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Settimana {Mathf.Min(partita.SettimanaInCorso, partita.Impostazioni.Durata)} / {partita.Impostazioni.Durata}", GUILayout.Width(150));

            Rect barra = GUILayoutUtility.GetRect(160f, 18f, GUILayout.Width(160f));
            GUI.Box(barra, GUIContent.none);
            var piena = new Rect(barra.x + 2f, barra.y + 2f, (barra.width - 4f) * (float)orologio.Frazione, barra.height - 4f);
            Color prima = GUI.color;
            GUI.color = Colori.TuSeguaci;
            GUI.DrawTexture(piena, Texture2D.whiteTexture);
            GUI.color = prima;

            GUILayout.Space(12);
            bool fermo = orologio.Motivo != MotivoPausa.Nessuno;
            if (GUILayout.Toggle(fermo, "Pausa", GUI.skin.button, GUILayout.Width(60)) != fermo) orologio.PausaORiprendi();
            for (int v = 1; v <= Orologio.VelocitaMassima; v++)
            {
                bool attiva = !fermo && orologio.Velocita == v;
                if (GUILayout.Toggle(attiva, $"{v}x", GUI.skin.button, GUILayout.Width(40)) && !attiva)
                    orologio.ImpostaVelocita(v);
            }

            GUILayout.Space(12);
            GUILayout.Label($"{MotivoInChiaro(orologio.Motivo)}");
            GUILayout.FlexibleSpace();
            string rivale = partita.Rivale == TipoRivale.BandaDelMercato ? "Banda del mercato" : "Attivista rivale";
            GUILayout.Label($"Isolati: tu {partita.IsolatiTenuti(IdFazione.Giocatore)} · {rivale} {partita.IsolatiTenuti(IdFazione.Rivale)}");
            GUILayout.EndHorizontal();

            GUILayout.Label("Spazio pausa · 1 2 3 velocità · Q E ruota · rotella o + − zoom · WASD, frecce o tasto destro sposta · Home vista iniziale");
            GUILayout.EndArea();
        }

        private void Finestre(float larghezza, float altezza)
        {
            Partita partita = _avvio.Partita;
            Orologio orologio = _avvio.Orologio;
            // In basso a destra: con la vista iniziale e lo schermo 16:9 la mappa li' non arriva.
            var area = new Rect(larghezza - 470f, altezza - 240f, 460f, 230f);

            switch (orologio.Motivo)
            {
                case MotivoPausa.Evento:
                    Evento evento = partita.EventoInAttesa;
                    Pannello(area);
                    GUILayout.Label($"Evento: {evento.Tipo}", _titolo);
                    GUILayout.Label($"Isolati coinvolti: {Elenco(evento.Isolati)}");
                    if (evento.Abitante.HasValue) GUILayout.Label($"Abitante: {evento.Abitante.Value}");
                    GUILayout.Label("(provvisorio: le scelte hanno il nome del codice)");
                    foreach (SceltaEvento scelta in evento.Scelte)
                    {
                        if (!GUILayout.Button(scelta.ToString(), GUILayout.Height(28))) continue;
                        EsitoAzione esito = _avvio.Scegli(scelta);
                        _rifiuto = esito.Fatta ? null : $"Scelta rifiutata: {esito.Motivo}";
                        break;
                    }

                    if (_rifiuto != null) GUILayout.Label(_rifiuto);
                    GUILayout.EndArea();
                    break;

                case MotivoPausa.CinqueIsolati:
                    Pannello(area);
                    GUILayout.Label("Il quartiere sta per essere tuo", _titolo);
                    GUILayout.Label($"Tieni {partita.Parametri.IsolatiPerVittoria} isolati: tienili per "
                                    + $"{partita.Parametri.SettimanePerVittoria} settimane di fila e hai vinto.");
                    if (GUILayout.Button("Riprendi", GUILayout.Height(32))) orologio.Riprendi();
                    GUILayout.EndArea();
                    break;

                case MotivoPausa.FinePartita:
                    Pannello(area);
                    GUILayout.Label(Vinta(partita.Esito) ? "Hai vinto" : "Hai perso", _titolo);
                    GUILayout.Label(EsitoInChiaro(partita));
                    GUILayout.Label($"Settimana {partita.Settimana} di {partita.Impostazioni.Durata} · seme {partita.Impostazioni.Seme}");
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Nuova partita", GUILayout.Height(32)))
                    {
                        _seme = null;
                        _avvio.NuovaPartita();
                    }

                    GUILayout.EndArea();
                    break;
            }
        }

        /// <summary>Il numero di ogni isolato sopra il suo blocco, per ritrovare quelli coinvolti negli eventi.</summary>
        private void NumeriIsolati(float scala)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            for (int id = 0; id < Rete.NumeroIsolati; id++)
            {
                Vector3 punto = _camera.WorldToScreenPoint(Mappa.CentroIsolato(id) + Vector3.up * Mappa.AltezzaBlocco);
                if (punto.z < 0f) continue;
                var dove = new Rect(punto.x / scala - 15f, (Screen.height - punto.y) / scala - 11f, 30f, 22f);
                Riempi(dove, Fondo);
                GUI.Label(dove, id.ToString(), _etichettaIsolato);
            }
        }

        private void Stili()
        {
            if (_titolo != null) return;
            _titolo = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _etichettaIsolato = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 14 };
            _etichettaIsolato.normal.textColor = Color.white;
            _pannello = new GUIStyle { padding = new RectOffset(10, 10, 8, 8) };
        }

        private void Pannello(Rect area)
        {
            Riempi(area, Fondo);
            GUILayout.BeginArea(area, _pannello);
        }

        private static void Riempi(Rect area, Color colore)
        {
            Color prima = GUI.color;
            GUI.color = colore;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = prima;
        }

        private static string Elenco(IReadOnlyList<int> numeri) =>
            numeri == null || numeri.Count == 0 ? "nessuno" : string.Join(", ", numeri);

        private static string MotivoInChiaro(MotivoPausa motivo)
        {
            switch (motivo)
            {
                case MotivoPausa.Giocatore: return "In pausa";
                case MotivoPausa.Evento: return "In pausa: scegli per l'evento";
                case MotivoPausa.CinqueIsolati: return "In pausa: 5 isolati";
                case MotivoPausa.FinePartita: return "Partita finita";
                default: return "";
            }
        }

        private static bool Vinta(EsitoPartita esito) =>
            esito == EsitoPartita.VittoriaPerControllo || esito == EsitoPartita.VittoriaAllaFine;

        /// <summary>Una frase breve per esito (§5). Le frasi vere arrivano al passo 5.</summary>
        private static string EsitoInChiaro(Partita partita)
        {
            switch (partita.Esito)
            {
                case EsitoPartita.VittoriaPerControllo:
                    return $"Il quartiere è tuo: {partita.Parametri.IsolatiPerVittoria} isolati per {partita.Parametri.SettimanePerVittoria} settimane di fila.";
                case EsitoPartita.VittoriaAllaFine: return "Il tempo è finito e sei in testa.";
                case EsitoPartita.BattutoDalRivale: return "Il rivale ha preso il quartiere.";
                case EsitoPartita.Arrestato: return "Ti hanno arrestato.";
                case EsitoPartita.RovesciatoDaUnaRivolta: return "Una rivolta ti ha cacciato dal quartiere.";
                case EsitoPartita.Abbandonato: return "Nessuno sta più con te.";
                case EsitoPartita.SconfittaAllaFine: return "Il tempo è finito e non sei in testa.";
                default: return "";
            }
        }
    }
}
