using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// I 9 isolati come blocchi e gli abitanti come pedine. Legge lo stato della partita e non lo cambia.
    /// Dopo uno scatto o una scelta i colori e le altezze sfumano verso quelli nuovi.
    /// </summary>
    public sealed class Mappa : MonoBehaviour
    {
        public const float LatoBlocco = 4f;
        public const float AltezzaBlocco = 0.4f;
        public const float Strada = 1.5f;
        public const float Passo = LatoBlocco + Strada;

        /// <summary>Mezzo lato della mappa, dal centro al bordo esterno dei blocchi d'angolo.</summary>
        public const float MezzaMappa = (Rete.Lato * LatoBlocco + (Rete.Lato - 1) * Strada) / 2f;

        public const float DiametroPedina = 0.35f;
        public const float AltezzaPedina = 0.6f;

        /// <summary>La pedina che si piega "china la testa".</summary>
        public const float AltezzaPedinaPiegata = 0.42f;

        /// <summary>Al massimo 4 pedine per fila; con 4 il passo tra due pedine e' 0,85.</summary>
        public const int PedinePerLato = 4;
        public const float PassoPedine = 0.85f;

        /// <summary>Il quadrato centrale del blocco dove stanno le pedine: 3,4 di lato.</summary>
        public const float LatoOccupato = PedinePerLato * PassoPedine;

        /// <summary>Durata della sfumatura a 1x; a 2x e 3x si divide per la velocita'.</summary>
        public const float DurataTransizione = 1.5f;

        /// <summary>Solo estetica: la simulazione non la vede. Ogni pedina gira intorno al suo posto.</summary>
        public const float VelocitaPasseggio = 0.3f;

        public const float RaggioPasseggio = 0.3f;

        /// <summary>Selezione: anello sotto la pedina e cornice intorno al blocco.</summary>
        public const float DiametroAnello = 0.6f;

        public const float LarghezzaCornice = 0.12f;
        public const float AltezzaCornice = 0.46f;

        /// <summary>Azione in mano (T19): anello sottile ai piedi dei bersagli validi, spesso sotto il mouse.</summary>
        public const float DiametroAnelloBersaglio = 0.5f;
        public const float DiametroAnelloSotto = 0.72f;

        /// <summary>Cornici degli isolati validi: un filo sottile lungo il bordo in alto, spessa quella sotto il mouse.</summary>
        public const float LarghezzaCorniceBersaglio = 0.08f;
        public const float AltezzaCorniceBersaglio = 0.08f;
        public const float LarghezzaCorniceSotto = 0.2f;

        /// <summary>Quanto scuriscono i non validi mentre si ha un'azione in mano.</summary>
        public const float Attenuati = 0.45f;

        private static readonly int ColoreBase = Shader.PropertyToID("_BaseColor");

        private readonly List<Pezzo> _blocchi = new List<Pezzo>();
        private readonly List<Pedina> _pedine = new List<Pedina>();

        /// <summary>Che cosa c'e' sotto un collider: un abitante o un isolato, con il suo id.</summary>
        private readonly Dictionary<Collider, (bool Abitante, int Id)> _sottoIlClic = new Dictionary<Collider, (bool, int)>();

        private readonly Dictionary<int, Pedina> _pedinaDi = new Dictionary<int, Pedina>();
        private Renderer _anello;
        private Renderer[] _cornice;

        /// <summary>Le cornici degli isolati coinvolti nell'evento in attesa (§6, passo 5b).</summary>
        private readonly List<Renderer[]> _corniciEvento = new List<Renderer[]>();

        /// <summary>Bersagli dell'azione in mano (T19). Null: nessuna azione in mano.</summary>
        private HashSet<int> _abitantiValidi, _isolatiValidi;
        private int? _sotto;
        private readonly List<Renderer> _anelliBersaglio = new List<Renderer>();
        private readonly List<int> _abitantiConAnello = new List<int>();
        private readonly List<Renderer[]> _corniciBersaglio = new List<Renderer[]>();
        private float _ultimoT = 1f;
        private Material _materialeCornici;
        private int? _abitanteScelto;
        private MaterialPropertyBlock _proprieta;
        private Partita _partita;
        private float _tempo, _durata = 1f;

        /// <summary>Le pedine passeggiano solo quando il tempo scorre.</summary>
        public bool Cammina { get; set; }

        /// <summary>Centro dell'isolato: riga id / 3 verso il fondo, colonna id % 3 verso destra, come in <see cref="Rete"/>.</summary>
        public static Vector3 CentroIsolato(int id)
        {
            float mezzo = (Rete.Lato - 1) / 2f;
            int riga = id / Rete.Lato, colonna = id % Rete.Lato;
            return new Vector3((colonna - mezzo) * Passo, 0f, (mezzo - riga) * Passo);
        }

        /// <summary>
        /// Dove stanno le pedine nel blocco, rispetto al suo centro (x verso destra, y verso il fondo).
        /// Tante file quante ne servono con al massimo 4 pedine, i posti divisi in parti uguali tra le file;
        /// ogni fila divide il lato occupato in celle uguali e mette una pedina al centro di ogni cella.
        /// Cosi' le pedine coprono tutto il blocco, centrate, con 10 come con 14 abitanti.
        /// </summary>
        public static Vector2[] PostiPedine(int quante)
        {
            var posti = new Vector2[quante];
            if (quante == 0) return posti;

            int file = (quante + PedinePerLato - 1) / PedinePerLato;
            int k = 0;
            for (int fila = 0; fila < file; fila++)
            {
                int inFila = quante / file + (fila < quante % file ? 1 : 0);
                float y = LatoOccupato / 2f - (fila + 0.5f) * LatoOccupato / file;
                for (int i = 0; i < inFila; i++)
                    posti[k++] = new Vector2(-LatoOccupato / 2f + (i + 0.5f) * LatoOccupato / inFila, y);
            }

            return posti;
        }

        public void Costruisci(Partita partita, Material blocco, Material pedina)
        {
            Svuota();
            _partita = partita;
            _proprieta ??= new MaterialPropertyBlock();

            float lato = 2f * (MezzaMappa + Strada);
            Renderer terreno = Crea(PrimitiveType.Cube, "Terreno", blocco, transform, false);
            terreno.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            terreno.transform.localScale = new Vector3(lato, 0.1f, lato);
            Colora(terreno, Colori.Strade);

            foreach (Isolato isolato in partita.Quartiere.Isolati)
            {
                Renderer r = Crea(PrimitiveType.Cube, $"Isolato {isolato.Id}", blocco, transform, true);
                _sottoIlClic[r.GetComponent<Collider>()] = (false, isolato.Id);
                r.transform.localPosition = CentroIsolato(isolato.Id) + Vector3.up * (AltezzaBlocco / 2f);
                r.transform.localScale = new Vector3(LatoBlocco, AltezzaBlocco, LatoBlocco);
                _blocchi.Add(new Pezzo { Renderer = r });

                Vector2[] posti = PostiPedine(isolato.Abitanti.Count);
                for (int k = 0; k < isolato.Abitanti.Count; k++)
                {
                    Abitante abitante = isolato.Abitanti[k];
                    var posto = new Vector3(posti[k].x, 0f, posti[k].y);

                    Renderer p = Crea(PrimitiveType.Cylinder, $"Abitante {abitante.Id}", pedina, transform, true);
                    _sottoIlClic[p.GetComponent<Collider>()] = (true, abitante.Id);
                    var nuova = new Pedina
                    {
                        Renderer = p,
                        Abitante = abitante,
                        Posto = CentroIsolato(isolato.Id) + posto,
                        Caso = new System.Random(abitante.Id)
                    };
                    _pedine.Add(nuova);
                    _pedinaDi[abitante.Id] = nuova;
                }
            }

            _anello = Crea(PrimitiveType.Cylinder, "Selezione: anello", blocco, transform, false);
            _anello.transform.localScale = new Vector3(DiametroAnello, 0.005f, DiametroAnello);
            Colora(_anello, Colori.Selezione);
            _materialeCornici = blocco;
            _cornice = CreaCornice("Selezione");

            Seleziona(null, null);
            Aggiorna(0f);
        }

        /// <summary>Che cosa c'e' sotto il clic. Falso se il collider non e' un abitante ne' un isolato.</summary>
        public bool Trova(Collider collider, out bool abitante, out int id)
        {
            abitante = false;
            id = -1;
            if (collider == null || !_sottoIlClic.TryGetValue(collider, out var dove)) return false;
            (abitante, id) = dove;
            return true;
        }

        /// <summary>Mostra la selezione: un abitante (anello) o un isolato (cornice), o niente.</summary>
        public void Seleziona(int? abitante, int? isolato)
        {
            _abitanteScelto = abitante.HasValue && _pedinaDi.ContainsKey(abitante.Value) ? abitante : null;
            if (_anello != null) _anello.gameObject.SetActive(_abitanteScelto.HasValue);
            MettiAnello();

            if (_cornice != null) MettiCornice(_cornice, isolato);
        }

        /// <summary>Incornicia gli isolati dell'evento in attesa; null o vuoto le toglie.</summary>
        public void Evidenzia(IReadOnlyList<int> isolati)
        {
            if (_materialeCornici == null) return;
            int quanti = isolati?.Count ?? 0;
            while (_corniciEvento.Count < quanti) _corniciEvento.Add(CreaCornice($"Evento {_corniciEvento.Count}"));
            for (int i = 0; i < _corniciEvento.Count; i++)
                MettiCornice(_corniciEvento[i], i < quanti ? isolati[i] : (int?)null);
        }

        /// <summary>Il punto sopra la testa di una pedina, dove si mostra la sua reazione.</summary>
        public Vector3 SopraLaPedina(int abitante)
        {
            if (!_pedinaDi.TryGetValue(abitante, out Pedina pedina)) return Vector3.zero;
            Transform t = pedina.Renderer.transform;
            return transform.TransformPoint(t.localPosition + Vector3.up * (pedina.AltezzaAttuale / 2f));
        }

        private Renderer[] CreaCornice(string nome)
        {
            var barre = new Renderer[4];
            for (int i = 0; i < barre.Length; i++)
            {
                barre[i] = Crea(PrimitiveType.Cube, $"{nome}: cornice {i}", _materialeCornici, transform, false);
                Colora(barre[i], Colori.Selezione);
                barre[i].gameObject.SetActive(false);
            }

            return barre;
        }

        /// <summary>4 listelli gialli intorno al blocco; null li nasconde.</summary>
        /// <param name="quota">L'altezza del centro dei listelli; senza, poggiano a terra.</param>
        private static void MettiCornice(Renderer[] barre, int? isolato, float larghezza = LarghezzaCornice, float altezza = AltezzaCornice, float? quota = null)
        {
            foreach (Renderer barra in barre) barra.gameObject.SetActive(isolato.HasValue);
            if (!isolato.HasValue) return;

            Vector3 c = CentroIsolato(isolato.Value) + Vector3.up * (quota ?? altezza / 2f);
            float fuori = LatoBlocco / 2f + larghezza / 2f, lungo = LatoBlocco + 2f * larghezza;
            Metti(barre[0], c + Vector3.forward * fuori, new Vector3(lungo, altezza, larghezza));
            Metti(barre[1], c + Vector3.back * fuori, new Vector3(lungo, altezza, larghezza));
            Metti(barre[2], c + Vector3.right * fuori, new Vector3(larghezza, altezza, LatoBlocco));
            Metti(barre[3], c + Vector3.left * fuori, new Vector3(larghezza, altezza, LatoBlocco));
        }

        /// <summary>
        /// L'azione in mano (T19): bersagli validi con anello o cornice gialla sottile, quello sotto il mouse spesso,
        /// i non validi scuriti. Con abitanti e isolati null si toglie tutto.
        /// </summary>
        public void MostraBersagli(IReadOnlyCollection<int> abitanti, IReadOnlyCollection<int> isolati, int? sotto)
        {
            if (_partita == null) return;
            _abitantiValidi = abitanti == null ? null : new HashSet<int>(abitanti);
            _isolatiValidi = isolati == null ? null : new HashSet<int>(isolati);
            _sotto = sotto;

            _abitantiConAnello.Clear();
            if (_abitantiValidi != null) _abitantiConAnello.AddRange(_abitantiValidi);
            while (_anelliBersaglio.Count < _abitantiConAnello.Count)
            {
                Renderer anello = Crea(PrimitiveType.Cylinder, $"Bersaglio: anello {_anelliBersaglio.Count}", _materialeCornici, transform, false);
                Colora(anello, Colori.Selezione);
                _anelliBersaglio.Add(anello);
            }

            for (int i = 0; i < _anelliBersaglio.Count; i++)
            {
                bool usato = i < _abitantiConAnello.Count;
                _anelliBersaglio[i].gameObject.SetActive(usato);
                if (!usato) continue;
                float diametro = _abitantiConAnello[i] == _sotto ? DiametroAnelloSotto : DiametroAnelloBersaglio;
                _anelliBersaglio[i].transform.localScale = new Vector3(diametro, 0.004f, diametro);
            }

            MettiAnelliBersaglio();

            int quante = _isolatiValidi?.Count ?? 0;
            while (_corniciBersaglio.Count < quante) _corniciBersaglio.Add(CreaCornice($"Bersaglio {_corniciBersaglio.Count}"));
            int j = 0;
            if (_isolatiValidi != null)
                foreach (int isolato in _isolatiValidi)
                {
                    bool spessa = isolato == _sotto;
                    if (spessa) MettiCornice(_corniciBersaglio[j++], isolato, LarghezzaCorniceSotto, AltezzaCornice);
                    else MettiCornice(_corniciBersaglio[j++], isolato, LarghezzaCorniceBersaglio, AltezzaCorniceBersaglio, AltezzaBlocco);
                }

            for (; j < _corniciBersaglio.Count; j++) MettiCornice(_corniciBersaglio[j], null);
            Disegna(_ultimoT);
        }

        private void MettiAnelliBersaglio()
        {
            for (int i = 0; i < _abitantiConAnello.Count && i < _anelliBersaglio.Count; i++)
            {
                if (!_pedinaDi.TryGetValue(_abitantiConAnello[i], out Pedina pedina)) continue;
                Vector3 piede = pedina.Renderer.transform.localPosition;
                _anelliBersaglio[i].transform.localPosition = new Vector3(piede.x, AltezzaBlocco + 0.003f, piede.z);
            }
        }

        private static void Metti(Renderer r, Vector3 dove, Vector3 scala)
        {
            r.transform.localPosition = dove;
            r.transform.localScale = scala;
        }

        /// <summary>L'anello segue la pedina, che passeggia.</summary>
        private void MettiAnello()
        {
            if (!_abitanteScelto.HasValue || _anello == null) return;
            Vector3 piede = _pedinaDi[_abitanteScelto.Value].Renderer.transform.localPosition;
            _anello.transform.localPosition = new Vector3(piede.x, AltezzaBlocco + 0.005f, piede.z);
        }

        /// <summary>Legge lo stato nuovo e fa partire la sfumatura dai colori di adesso.</summary>
        public void Aggiorna(float durata)
        {
            if (_partita == null) return;

            for (int i = 0; i < _blocchi.Count; i++)
                _blocchi[i].Verso(Colori.DellIsolato(_partita, _partita.Quartiere.Isolati[i]), AltezzaBlocco);

            foreach (Pedina pedina in _pedine)
            {
                Posizione posizione = _partita.PosizioneDi(pedina.Abitante);
                float altezza = posizione.Tipo == TipoPosizione.SiPiega ? AltezzaPedinaPiegata : AltezzaPedina;
                pedina.Verso(Colori.DellaPedina(posizione), altezza);
            }

            _tempo = 0f;
            _durata = durata;
            Disegna(durata <= 0f ? 1f : 0f);
        }

        public void Svuota()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            _blocchi.Clear();
            _pedine.Clear();
            _pedinaDi.Clear();
            _sottoIlClic.Clear();
            _anello = null;
            _cornice = null;
            _corniciEvento.Clear();
            _anelliBersaglio.Clear();
            _abitantiConAnello.Clear();
            _corniciBersaglio.Clear();
            _abitantiValidi = _isolatiValidi = null;
            _sotto = null;
            _materialeCornici = null;
            _abitanteScelto = null;
            _partita = null;
        }

        private void Update()
        {
            if (_partita == null) return;

            float dt = Time.deltaTime;
            if (_tempo < _durata)
            {
                _tempo = Mathf.Min(_tempo + dt, _durata);
                Disegna(_tempo / _durata);
            }

            if (Cammina)
                foreach (Pedina pedina in _pedine)
                {
                    pedina.Passeggia(dt);
                    pedina.Metti();
                }

            MettiAnello();
            MettiAnelliBersaglio();
        }

        private void Disegna(float t)
        {
            _ultimoT = t;
            for (int i = 0; i < _blocchi.Count; i++)
            {
                Color colore = _blocchi[i].Colore(t);
                if (_isolatiValidi != null && !_isolatiValidi.Contains(i)) colore = Scurito(colore);
                Colora(_blocchi[i].Renderer, colore);
            }

            foreach (Pedina pedina in _pedine)
            {
                Color colore = pedina.Colore(t);
                if (_abitantiValidi != null && !_abitantiValidi.Contains(pedina.Abitante.Id)) colore = Scurito(colore);
                Colora(pedina.Renderer, colore);
                pedina.AltezzaAttuale = pedina.Altezza(t);
                pedina.Metti();
            }
        }

        private static Color Scurito(Color c) => new Color(c.r * Attenuati, c.g * Attenuati, c.b * Attenuati, c.a);

        private void Colora(Renderer r, Color colore)
        {
            r.GetPropertyBlock(_proprieta);
            _proprieta.SetColor(ColoreBase, colore);
            r.SetPropertyBlock(_proprieta);
        }

        /// <param name="cliccabile">Blocchi e pedine tengono il collider, per la selezione con il clic.</param>
        private static Renderer Crea(PrimitiveType tipo, string nome, Material materiale, Transform genitore, bool cliccabile)
        {
            GameObject oggetto = GameObject.CreatePrimitive(tipo);
            oggetto.name = nome;
            if (!cliccabile) Destroy(oggetto.GetComponent<Collider>());
            oggetto.transform.SetParent(genitore, false);
            var r = oggetto.GetComponent<Renderer>();
            r.sharedMaterial = materiale;
            return r;
        }

        /// <summary>Un oggetto che sfuma da un colore e un'altezza a quelli nuovi.</summary>
        private class Pezzo
        {
            public Renderer Renderer;
            private Color _da, _a, _attuale;
            private float _altezzaDa, _altezzaA, _altezzaAttuale;
            private bool _iniziato;

            /// <summary>La nuova sfumatura parte da dov'era arrivata quella di prima.</summary>
            public void Verso(Color colore, float altezza)
            {
                if (!_iniziato)
                {
                    _attuale = colore;
                    _altezzaAttuale = altezza;
                    _iniziato = true;
                }

                _da = _attuale;
                _altezzaDa = _altezzaAttuale;
                _a = colore;
                _altezzaA = altezza;
            }

            public Color Colore(float t) => _attuale = Color.Lerp(_da, _a, t);

            public float Altezza(float t) => _altezzaAttuale = Mathf.Lerp(_altezzaDa, _altezzaA, t);
        }

        private sealed class Pedina : Pezzo
        {
            public Abitante Abitante;
            public Vector3 Posto;
            public System.Random Caso;
            public float AltezzaAttuale = AltezzaPedina;
            private Vector2 _scarto, _meta;
            private bool _haMeta;

            /// <summary>Cammina verso un punto a caso vicino al suo posto; arrivata, ne sceglie un altro.</summary>
            public void Passeggia(float dt)
            {
                if (!_haMeta)
                {
                    double angolo = Caso.NextDouble() * 2 * System.Math.PI;
                    double raggio = RaggioPasseggio * System.Math.Sqrt(Caso.NextDouble());
                    _meta = new Vector2((float)(raggio * System.Math.Cos(angolo)), (float)(raggio * System.Math.Sin(angolo)));
                    _haMeta = true;
                }

                _scarto = Vector2.MoveTowards(_scarto, _meta, VelocitaPasseggio * dt);
                if (_scarto == _meta) _haMeta = false;
            }

            public void Metti()
            {
                Transform t = Renderer.transform;
                t.localPosition = Posto + new Vector3(_scarto.x, AltezzaBlocco + AltezzaAttuale / 2f, _scarto.y);
                t.localScale = new Vector3(DiametroPedina, AltezzaAttuale / 2f, DiametroPedina);
            }
        }
    }
}
