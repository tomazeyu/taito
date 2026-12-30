using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// I 9 isolati come blocchi e gli abitanti come omini (T22). Legge lo stato della partita e non lo cambia.
    /// Dopo uno scatto o una scelta i colori e la postura sfumano verso quelli nuovi.
    /// </summary>
    public sealed partial class Mappa : MonoBehaviour
    {
        /// <summary>Il blocco con il marciapiede (T22, come la bozza): lotto 4 e marciapiede 0,25; strade da 1.</summary>
        public const float LatoBlocco = 4.5f;
        public const float LatoLotto = PostiPersone.LatoLotto;
        public const float AltezzaBlocco = 0.4f;
        public const float AltezzaMarciapiede = 0.3f;
        public const float Strada = 1f;
        public const float Passo = LatoBlocco + Strada;

        /// <summary>Mezzo lato della mappa, dal centro al bordo esterno dei blocchi d'angolo.</summary>
        public const float MezzaMappa = (Rete.Lato * LatoBlocco + (Rete.Lato - 1) * Strada) / 2f;

        /// <summary>Durata della sfumatura a 1x; a 2x e 3x si divide per la velocita'.</summary>
        public const float DurataTransizione = 1.5f;

        /// <summary>Solo estetica: la simulazione non la vede. Ogni persona gira intorno al suo posto.</summary>
        public const float VelocitaPasseggio = 0.12f;

        /// <summary>Selezione: disco sotto la persona (largo quanto l'anello dei bersagli) e cornice intorno al blocco.</summary>
        public const float DiametroAnello = 0.74f;

        /// <summary>
        /// Cornice della selezione intorno al marciapiede: poco piu' alta di lui (T22), cosi' la staccionata della difesa
        /// resta visibile sopra.
        /// </summary>
        public const float LarghezzaCornice = 0.12f;
        public const float AltezzaCornice = AltezzaMarciapiede + 0.07f;

        /// <summary>
        /// Azione in mano (T19, ritoccato dopo T20): anello vuoto ai piedi dei bersagli validi, fuori dall'arco della
        /// quota, cosi' non lo copre; piu' largo sotto il mouse. Raggi interno ed esterno. Con gli omini (T22): da fermi
        /// gli anelli di due vicini non si sovrappongono.
        /// </summary>
        public const float RaggioAnelloDentro = 0.335f;
        public const float RaggioAnelloFuori = 0.37f;
        public const float RaggioAnelloSotto = 0.42f;

        /// <summary>Arco della quota (T20), largo quanto basta a uscire bene da sotto l'omino: raggi interno ed esterno.</summary>
        public const float RaggioArcoDentro = 0.225f;
        public const float RaggioArcoFuori = 0.325f;

        /// <summary>Archi e anelli stanno sopra il disco della selezione, che altrimenti li copre.</summary>
        public const float SopraIlBlocco = 0.014f;

        /// <summary>Stella dei militanti (T20): raggio, bordo scuro e altezza sopra la testa.</summary>
        public const float RaggioStella = 0.12f;
        public const float BordoStella = 0.035f;
        public const float SopraLaTesta = 0.14f;

        /// <summary>
        /// Bordo tratteggiato dell'isolato puntato dal rivale (T20): sopra il lotto, lungo il bordo e dentro il filo
        /// giallo dei bersagli, cosi' si vede da tutte e 4 le viste. Trattini per lato, spessore, altezza, rientro.
        /// </summary>
        public const int TrattiniPerLato = 7;
        public const float LarghezzaTratteggio = 0.14f;
        public const float AltezzaTratteggio = 0.05f;
        public const float RientroTratteggio = 0.07f;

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
        private Renderer[] _corniceAlPassaggio; // T59: l'isolato (o la sua targa) sotto il mouse
        private int? _alPassaggio;

        /// <summary>T59: il colore della cornice al passaggio: chiara, diversa dal giallo della selezione.</summary>
        public static readonly Color ColoreAlPassaggio = new Color(1f, 1f, 1f, 1f);

        /// <summary>
        /// T59: una cornice chiara e sottile intorno all'isolato sotto il mouse o sotto la sua targa (null la toglie): passando
        /// sulla targa si illumina il suo isolato. Non sopra la selezione.
        /// </summary>
        public void AlPassaggio(int? isolato)
        {
            if (_materialeCornici == null || isolato == _alPassaggio) return;
            _alPassaggio = isolato;
            if (_corniceAlPassaggio == null)
            {
                _corniceAlPassaggio = CreaCornice("Al passaggio");
                foreach (Renderer barra in _corniceAlPassaggio) Colora(barra, ColoreAlPassaggio);
            }

            MettiCornice(_corniceAlPassaggio, isolato, LarghezzaCornice * 0.6f, AltezzaCornice * 0.8f);
        }

        /// <summary>Le cornici degli isolati coinvolti nell'evento in attesa (§6, passo 5b).</summary>
        private readonly List<Renderer[]> _corniciEvento = new List<Renderer[]>();

        /// <summary>Bersagli dell'azione in mano (T19). Null: nessuna azione in mano.</summary>
        private HashSet<int> _abitantiValidi, _isolatiValidi;
        private int? _sotto;
        private readonly List<Renderer> _anelliBersaglio = new List<Renderer>();
        private readonly List<int> _abitantiConAnello = new List<int>();
        private readonly List<Renderer[]> _corniciBersaglio = new List<Renderer[]>();
        private float _ultimoT = 1f;

        /// <summary>Segni del passo B (T20): arco della quota e stella per pedina, tratteggio dell'isolato puntato.</summary>
        private readonly Dictionary<int, Renderer> _archi = new Dictionary<int, Renderer>();
        private readonly Dictionary<int, (Renderer Stella, Renderer Bordo)> _stelle = new Dictionary<int, (Renderer, Renderer)>();
        private readonly Dictionary<(float, float, int), Mesh> _formeArco = new Dictionary<(float, float, int), Mesh>();
        private Mesh _formaStella, _formaBordoStella;
        /// <summary>Rivale vivo 1d: un tratteggio per ognuno dei (fino a) due isolati che la voce nomina.</summary>
        private Renderer[][] _tratteggio;
        private static readonly Color ScuroStella = new Color(0.11f, 0.1f, 0.09f);
        private static readonly Color Militante = new Color(0.58f, 0.77f, 0.99f);
        private Material _materialeCornici, _materialePiatto;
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

        /// <param name="piatto">Senza luce (T22): contorno dei divisi in colore pieno. Se manca, quello delle pedine.</param>
        public void Costruisci(Partita partita, Material blocco, Material pedina, Material piatto = null)
        {
            _materialePiatto = piatto != null ? piatto : pedina;
            Svuota();
            _partita = partita;
            _proprieta ??= new MaterialPropertyBlock();

            _materialeCornici = blocco;
            _materialeParchi = blocco;
            CostruisciFondale(blocco);

            foreach (Isolato isolato in partita.Quartiere.Isolati)
            {
                Renderer marciapiede = Crea(PrimitiveType.Cube, $"Isolato {isolato.Id}: marciapiede", blocco, transform, true);
                _sottoIlClic[marciapiede.GetComponent<Collider>()] = (false, isolato.Id);
                marciapiede.transform.localPosition = CentroIsolato(isolato.Id) + Vector3.up * (AltezzaMarciapiede / 2f);
                marciapiede.transform.localScale = new Vector3(LatoBlocco, AltezzaMarciapiede, LatoBlocco);
                Colora(marciapiede, Colori.Marciapiede);
                _marciapiedi.Add(marciapiede);

                Renderer r = Crea(PrimitiveType.Cube, $"Isolato {isolato.Id}", blocco, transform, true);
                _sottoIlClic[r.GetComponent<Collider>()] = (false, isolato.Id);
                r.transform.localPosition = CentroIsolato(isolato.Id) + Vector3.up * (AltezzaBlocco / 2f);
                r.transform.localScale = new Vector3(LatoLotto, AltezzaBlocco, LatoLotto);
                _blocchi.Add(new Pezzo { Renderer = r });

                (float X, float Z)[] posti = PostiPersone.Di(isolato.Abitanti.Count);
                for (int k = 0; k < isolato.Abitanti.Count; k++)
                {
                    Abitante abitante = isolato.Abitanti[k];
                    Pedina nuova = CreaOmino(abitante, pedina);
                    nuova.Posto = CentroIsolato(isolato.Id) + new Vector3(posti[k].X, 0f, posti[k].Z);
                    _pedine.Add(nuova);
                    _pedinaDi[abitante.Id] = nuova;
                }
            }

            _anello = Crea(PrimitiveType.Cylinder, "Selezione: anello", blocco, transform, false);
            _materialeAnello = blocco; // T66: i dischi del gruppo
            _anello.transform.localScale = new Vector3(DiametroAnello, 0.005f, DiametroAnello);
            Colora(_anello, Colori.Selezione);
            _cornice = CreaCornice("Selezione");
            CostruisciSedi(blocco);
            CostruisciLotti(blocco);

            CostruisciLegno(); // paese di legno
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

        /// <summary>Il punto in cima alla testa di una persona, dove si mostra la sua reazione.</summary>
        /// <summary>Il centro della testa di ogni persona, nel mondo: per i fumetti, che cercano il posto che ne copre meno.</summary>
        public void CentriDelleTeste(List<Vector3> dove)
        {
            dove.Clear();
            foreach (Pedina pedina in _pedinaDi.Values) dove.Add(transform.TransformPoint(TestaDiLegno(pedina) ?? pedina.CentroTesta));
        }

        /// <summary>I piedi della persona, nel mondo: le onde e l'ombra degli archi (T26).</summary>
        public Vector3 PiediDellaPedina(int abitante)
        {
            if (!_pedinaDi.TryGetValue(abitante, out Pedina pedina)) return Vector3.zero;
            return transform.TransformPoint(pedina.Radice.localPosition);
        }

        public Vector3 SopraLaPedina(int abitante)
        {
            if (!_pedinaDi.TryGetValue(abitante, out Pedina pedina)) return Vector3.zero;
            return transform.TransformPoint(SopraIlLegno(pedina) ?? pedina.CentroTesta + Vector3.up * Omino.RaggioTesta);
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
                Renderer anello = Crea(PrimitiveType.Quad, $"Bersaglio: anello {_anelliBersaglio.Count}", _materialeCornici, transform, false);
                Colora(anello, Colori.Selezione);
                _anelliBersaglio.Add(anello);
            }

            for (int i = 0; i < _anelliBersaglio.Count; i++)
            {
                bool usato = i < _abitantiConAnello.Count;
                _anelliBersaglio[i].gameObject.SetActive(usato);
                if (!usato) continue;
                float fuori = _abitantiConAnello[i] == _sotto ? RaggioAnelloSotto : RaggioAnelloFuori;
                _anelliBersaglio[i].GetComponent<MeshFilter>().sharedMesh = FormaCorona(RaggioAnelloDentro, fuori, PassiArco);
                _anelliBersaglio[i].transform.localScale = Vector3.one;
                _anelliBersaglio[i].transform.localRotation = Quaternion.identity;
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
                    else MettiCornice(_corniciBersaglio[j++], isolato, LarghezzaCorniceBersaglio, AltezzaCorniceBersaglio, AltezzaMarciapiede);
                }

            for (; j < _corniciBersaglio.Count; j++) MettiCornice(_corniciBersaglio[j], null);
            Disegna(_ultimoT);
        }

        private void MettiAnelliBersaglio()
        {
            for (int i = 0; i < _abitantiConAnello.Count && i < _anelliBersaglio.Count; i++)
            {
                if (!_pedinaDi.TryGetValue(_abitantiConAnello[i], out Pedina pedina)) continue;
                Vector3 piede = pedina.Radice.localPosition;
                _anelliBersaglio[i].transform.localPosition = new Vector3(piede.x, AltezzaBlocco + SopraIlBlocco, piede.z);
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
            Vector3 piede = _pedinaDi[_abitanteScelto.Value].Radice.localPosition;
            _anello.transform.localPosition = new Vector3(piede.x, AltezzaBlocco + 0.005f, piede.z);
        }

        /// <summary>Legge lo stato nuovo e fa partire la sfumatura dai colori di adesso.</summary>
        public void Aggiorna(float durata)
        {
            if (_partita == null) return;

            _previsioneSoldi = null;
            _giraOra = durata > 0f && Animazioni; // paese di legno: i movimenti partono solo cosi'
            for (int i = 0; i < _blocchi.Count; i++)
                _blocchi[i].Verso(ColoreConBuio(_partita.Quartiere.Isolati[i]), AltezzaBlocco);

            foreach (Pedina pedina in _pedine) pedina.Verso(AspettoNellaVista(pedina.Abitante));

            _tempo = 0f;
            _durata = durata;
            Disegna(durata <= 0f ? 1f : 0f);
            AggiornaSegni();
            AggiornaParchi();
            AggiornaEdifici();
            AggiornaAspetti();
            AggiornaLavoro();
            AggiornaLavori();
            AggiornaSituazioni();
            AggiornaCartelli(); // T70
            AggiornaMosseDelRivale(); // rivale vivo 7
            AggiornaLegno(durata); // paese di legno
            AggiornaTavola(durata);
            NascondiSegniDiPrima();
        }

        /// <summary>Arco della quota a chi non sta con nessuno, stella ai tuoi militanti, tratteggio dell'isolato puntato.</summary>
        private void AggiornaSegni()
        {
            if (_partita == null || _materialeCornici == null) return;
            foreach (Pedina pedina in _pedine)
            {
                int id = pedina.Abitante.Id;
                (IdFazione Verso, double Quota)? quota = QuotaAnello.Di(_partita, pedina.Abitante);
                if (quota.HasValue)
                {
                    if (!_archi.TryGetValue(id, out Renderer arco))
                    {
                        arco = Crea(PrimitiveType.Quad, $"Arco {id}", _materialeCornici, transform, false);
                        _archi[id] = arco;
                    }

                    int passi = Mathf.Clamp(Mathf.RoundToInt((float)quota.Value.Quota * PassiArco), 1, PassiArco);
                    arco.GetComponent<MeshFilter>().sharedMesh = FormaCorona(RaggioArcoDentro, RaggioArcoFuori, passi);
                    arco.transform.localScale = Vector3.one;
                    arco.transform.localRotation = Quaternion.identity;
                    Colora(arco, quota.Value.Verso == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci);
                    arco.gameObject.SetActive(true);
                }
                else if (_archi.TryGetValue(id, out Renderer arco))
                {
                    arco.gameObject.SetActive(false);
                }

                bool militante = _partita.EMilitante(pedina.Abitante, IdFazione.Giocatore);
                if (militante && !_stelle.ContainsKey(id))
                {
                    Renderer bordo = Crea(PrimitiveType.Quad, $"Stella {id}: bordo", _materialeCornici, transform, false);
                    bordo.GetComponent<MeshFilter>().sharedMesh = FormaStella(RaggioStella + BordoStella, ref _formaBordoStella);
                    Colora(bordo, ScuroStella);
                    Renderer stella = Crea(PrimitiveType.Quad, $"Stella {id}", _materialeCornici, transform, false);
                    stella.GetComponent<MeshFilter>().sharedMesh = FormaStella(RaggioStella, ref _formaStella);
                    Colora(stella, Militante);
                    _stelle[id] = (stella, bordo);
                }

                if (_stelle.TryGetValue(id, out var segno))
                {
                    segno.Stella.gameObject.SetActive(militante);
                    segno.Bordo.gameObject.SetActive(militante);
                    // T61: il militante con un tuo incarico ha il bordo della stella del tuo colore, e la stella piu' grande.
                    bool incaricato = militante && _partita.IncaricoDi(id)?.Di == IdFazione.Giocatore;
                    Colora(segno.Bordo, incaricato ? Colori.TuSeguaci : ScuroStella);
                    float scala = incaricato ? 1.35f : 1f;
                    segno.Stella.transform.localScale = Vector3.one * scala;
                    segno.Bordo.transform.localScale = Vector3.one * scala;
                }
            }

            AggiornaIncerti(); // fermento 3c
            AggiornaInformatori(); // rivale vivo 3
            IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(_partita);
            if (_tratteggio == null)
            {
                _tratteggio = new Renderer[2][];
                for (int n = 0; n < _tratteggio.Length; n++)
                {
                    _tratteggio[n] = new Renderer[4 * TrattiniPerLato];
                    for (int i = 0; i < _tratteggio[n].Length; i++)
                    {
                        _tratteggio[n][i] = Crea(PrimitiveType.Cube, $"Puntato {n}: trattino {i}", _materialeCornici, transform, false);
                        Colora(_tratteggio[n][i], Colori.RivaleSeguaci);
                    }
                }
            }

            for (int n = 0; n < _tratteggio.Length; n++)
                MettiTratteggio(_tratteggio[n], n < puntati.Count ? puntati[n] : (int?)null);
            AggiornaStaccionate();
            MettiSegni();
        }

        /// <summary>Trattini arancio lungo i 4 lati, sul bordo del blocco.</summary>
        private static void MettiTratteggio(Renderer[] tratteggio, int? isolato)
        {
            foreach (Renderer t in tratteggio) t.gameObject.SetActive(isolato.HasValue);
            if (!isolato.HasValue) return;

            Vector3 c = CentroIsolato(isolato.Value) + Vector3.up * (AltezzaBlocco + AltezzaTratteggio / 2f);
            float fuori = LatoLotto / 2f - RientroTratteggio;
            float lungo = 2f * fuori / (2f * TrattiniPerLato - 1f);
            int k = 0;
            for (int lato = 0; lato < 4; lato++)
            {
                Vector3 normale = lato == 0 ? Vector3.forward : lato == 1 ? Vector3.back : lato == 2 ? Vector3.right : Vector3.left;
                Vector3 lungoIl = lato < 2 ? Vector3.right : Vector3.forward;
                for (int i = 0; i < TrattiniPerLato; i++)
                {
                    float x = -fuori + lungo / 2f + i * 2f * lungo;
                    Vector3 scala = lato < 2
                        ? new Vector3(lungo, AltezzaTratteggio, LarghezzaTratteggio)
                        : new Vector3(LarghezzaTratteggio, AltezzaTratteggio, lungo);
                    Metti(tratteggio[k++], c + normale * fuori + lungoIl * x, scala);
                }
            }
        }

        /// <summary>Archi ai piedi, stelle sopra la testa e rivolte alla telecamera: seguono le pedine che passeggiano.</summary>
        private void MettiSegni()
        {
            Camera camera = Camera.main;
            foreach (KeyValuePair<int, Renderer> arco in _archi)
            {
                if (!arco.Value.gameObject.activeSelf || !_pedinaDi.TryGetValue(arco.Key, out Pedina pedina)) continue;
                Vector3 piede = pedina.Radice.localPosition;
                arco.Value.transform.localPosition = new Vector3(piede.x, AltezzaBlocco + SopraIlBlocco, piede.z);
            }

            foreach (KeyValuePair<int, (Renderer Stella, Renderer Bordo)> stella in _stelle)
            {
                if (!stella.Value.Stella.gameObject.activeSelf || !_pedinaDi.TryGetValue(stella.Key, out Pedina pedina)) continue;
                Vector3 sopra = pedina.CentroTesta + Vector3.up * (Omino.RaggioTesta + SopraLaTesta);
                Quaternion verso = camera != null ? Quaternion.Inverse(transform.rotation) * camera.transform.rotation : Quaternion.identity;
                Vector3 dietro = camera != null ? transform.InverseTransformDirection(camera.transform.forward) * 0.01f : Vector3.zero;
                stella.Value.Stella.transform.localPosition = sopra;
                stella.Value.Stella.transform.localRotation = verso;
                stella.Value.Bordo.transform.localPosition = sopra + dietro;
                stella.Value.Bordo.transform.localRotation = verso;
            }

            MettiIncerti(camera); // fermento 3c
            MettiInformatori(camera); // rivale vivo 3
        }

        /// <summary>In quanti passi si divide il giro dell'arco: la quota si arrotonda a 1/20.</summary>
        public const int PassiArco = 20;

        /// <summary>
        /// Un settore di corona circolare piatto, da 0 a passi/20 del giro (20: l'anello intero); una forma per
        /// raggi e passi, riusata.
        /// </summary>
        private Mesh FormaCorona(float dentro, float fuori, int passi)
        {
            var chiave = (dentro, fuori, passi);
            if (_formeArco.TryGetValue(chiave, out Mesh forma)) return forma;
            int spicchi = passi * 3;
            float giro = (float)passi / PassiArco * Mathf.PI * 2f;
            var vertici = new Vector3[(spicchi + 1) * 2];
            var triangoli = new int[spicchi * 6];
            for (int i = 0; i <= spicchi; i++)
            {
                // Parte da davanti (verso -z) e gira in senso orario visto dall'alto.
                float a = -Mathf.PI / 2f - giro * i / spicchi;
                var verso = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertici[2 * i] = verso * dentro;
                vertici[2 * i + 1] = verso * fuori;
                if (i == spicchi) break;
                int t = i * 6, v = 2 * i;
                triangoli[t] = v; triangoli[t + 1] = v + 1; triangoli[t + 2] = v + 3;
                triangoli[t + 3] = v; triangoli[t + 4] = v + 3; triangoli[t + 5] = v + 2;
            }

            forma = new Mesh { name = $"Arco {passi}", vertices = vertici, triangles = triangoli };
            forma.RecalculateNormals();
            if (forma.normals.Length > 0 && forma.normals[0].y < 0) forma.triangles = Rovescia(triangoli);
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            _formeArco[chiave] = forma;
            return forma;
        }

        /// <summary>Una stella a 5 punte nel piano XY, con la faccia verso -Z (verso la telecamera, che guarda lungo +Z).</summary>
        private static Mesh FormaStella(float raggio, ref Mesh forma)
        {
            if (forma != null) return forma;
            var vertici = new Vector3[11];
            vertici[0] = Vector3.zero;
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? raggio : raggio * 0.45f;
                vertici[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }

            var triangoli = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                int a = i + 1, b = (i + 1) % 10 + 1;
                triangoli.AddRange(new[] { 0, a, b });
            }

            forma = new Mesh { name = "Stella", vertices = vertici, triangles = triangoli.ToArray() };
            forma.RecalculateNormals();
            if (forma.normals[0].z > 0) forma.triangles = Rovescia(triangoli.ToArray());
            forma.RecalculateNormals();
            forma.RecalculateBounds();
            return forma;
        }

        private static int[] Rovescia(int[] triangoli) => FormeMappa.Rovescia(triangoli);

        public void Svuota()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Togli(transform.GetChild(i).gameObject);
            _blocchi.Clear();
            SvuotaTavola(); // paese di legno
            SvuotaMovimenti();
            _pedine.Clear();
            _pedinaDi.Clear();
            _sottoIlClic.Clear();
            _anello = null;
            _anelliGruppo.Clear(); // T66
            _gruppoScelto.Clear();
            _cornice = null;
            _corniciEvento.Clear();
            _anelliBersaglio.Clear();
            _archi.Clear();
            _stelle.Clear();
            _informatori.Clear(); // rivale vivo 3
            SvuotaMosseDelRivale(); // rivale vivo 7
            SvuotaIntagliati(); // T70
            SvuotaSituazioni(); // rivale vivo 7: fiamme e sbarre della partita di prima
            _corniceAlPassaggio = null; // T59
            _alPassaggio = null;
            _tratteggio = null;
            _abitantiConAnello.Clear();
            _corniciBersaglio.Clear();
            _abitantiValidi = _isolatiValidi = null;
            _sotto = null;
            _materialeCornici = null;
            _abitanteScelto = null;
            _staccionate.Clear();
            _tentativi.Clear();
            _parchi.Clear();
            SvuotaEdifici();
            SvuotaFantasma();
            SvuotaLegno(); // paese di legno
            _aspetti.Clear();
            System.Array.Clear(_tratteggiVoce, 0, _tratteggiVoce.Length);
            _sedi[0] = _sedi[1] = null;
            _stoffe[0] = _stoffe[1] = null;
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
            MettiAnelliGruppo(); // T66
            MettiAnelliBersaglio();
            MettiSegni();
            AlzaStaccionate(dt);
            MettiSedi();
            Lampeggia();
            AnimaMosseDelRivale(Time.unscaledDeltaTime); // rivale vivo 7: tempo vero, come le reazioni
            MettiLegno(Time.unscaledDeltaTime); // paese di legno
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

            ColoraTavola(); // paese di legno

            foreach (Pedina pedina in _pedine)
            {
                pedina.Sfuma(t);
                bool scuro = _abitantiValidi != null && !_abitantiValidi.Contains(pedina.Abitante.Id);
                if (_legnoAcceso)
                {
                    // Paese di legno: il colore sta nei vertici; qui solo lo scuro dei non bersagli.
                    ColoraLegno(pedina, scuro);
                    pedina.ContornoCorpo.enabled = pedina.ContornoTesta.enabled = false;
                    pedina.Metti();
                    continue;
                }

                for (int m = 0; m < 2; m++)
                {
                    Color colore = scuro ? Scurito(pedina.ColoreMeta[m]) : pedina.ColoreMeta[m];
                    Colora(pedina.Corpo[m], colore);
                    Colora(pedina.Testa[m], colore);
                }

                pedina.ContornoCorpo.enabled = pedina.ContornoTesta.enabled = pedina.ConContorno;
                if (pedina.ConContorno)
                {
                    Color c = scuro ? Scurito(pedina.ColoreContorno) : pedina.ColoreContorno;
                    Colora(pedina.ContornoCorpo, c);
                    Colora(pedina.ContornoTesta, c);
                }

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

        /// <summary>Distrugge un oggetto: in gioco a fine fotogramma, nei test in Unity (fuori dal gioco) subito.</summary>
        private static void Togli(Object oggetto)
        {
            if (Application.isPlaying) Destroy(oggetto);
            else DestroyImmediate(oggetto);
        }

        /// <param name="cliccabile">Blocchi e pedine tengono il collider, per la selezione con il clic.</param>
        private static Renderer Crea(PrimitiveType tipo, string nome, Material materiale, Transform genitore, bool cliccabile)
        {
            GameObject oggetto = GameObject.CreatePrimitive(tipo);
            oggetto.name = nome;
            if (!cliccabile) Togli(oggetto.GetComponent<Collider>());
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

        /// <summary>
        /// Una persona (T22): la radice ai piedi passeggia; il corpo si inclina e si abbassa, la testa va avanti e giu'
        /// quando si piega. Corpo e testa sono in due meta' (stesso colore se non e' divisa), con il guscio del contorno.
        /// </summary>
        private sealed class Pedina
        {
            public Abitante Abitante;
            public Vector3 Posto;
            public System.Random Caso;
            public Transform Radice, CorpoPerno, TestaPerno;
            public readonly Renderer[] Corpo = new Renderer[2], Testa = new Renderer[2];
            public Renderer ContornoCorpo, ContornoTesta;

            public readonly Color[] ColoreMeta = new Color[2];
            public Color ColoreContorno;
            public bool ConContorno;
            private readonly Color[] _metaDa = new Color[2], _metaA = new Color[2];
            private Color _contornoDa, _contornoA;
            private bool _haContornoDa, _haContornoA, _iniziata;
            private float _piegaDa, _piegaA, _piega;
            private Vector2 _scarto, _meta;
            private bool _haMeta;

            /// <summary>La sfumatura nuova parte da dov'era arrivata quella di prima.</summary>
            public void Verso(Aspetto aspetto)
            {
                Color a = Colori.DellaTinta(aspetto.Meta), b = Colori.DellaTinta(aspetto.AltraMeta);
                Color contorno = aspetto.Contorno.HasValue ? Colori.DellaTinta(aspetto.Contorno.Value) : a;
                float piega = aspetto.Piegato ? 1f : 0f;
                if (!_iniziata)
                {
                    ColoreMeta[0] = a;
                    ColoreMeta[1] = b;
                    ColoreContorno = contorno;
                    _piega = piega;
                    _haContornoA = aspetto.Contorno.HasValue;
                    _iniziata = true;
                }

                _metaDa[0] = ColoreMeta[0];
                _metaDa[1] = ColoreMeta[1];
                _contornoDa = ColoreContorno;
                _haContornoDa = _haContornoA;
                _piegaDa = _piega;
                _metaA[0] = a;
                _metaA[1] = b;
                _contornoA = contorno;
                _haContornoA = aspetto.Contorno.HasValue;
                _piegaA = piega;
            }

            public void Sfuma(float t)
            {
                ColoreMeta[0] = Color.Lerp(_metaDa[0], _metaA[0], t);
                ColoreMeta[1] = Color.Lerp(_metaDa[1], _metaA[1], t);

                // Il contorno che compare parte dal colore del corpo; quello che sparisce ci torna.
                Color da = _haContornoDa ? _contornoDa : ColoreMeta[0], a = _haContornoA ? _contornoA : ColoreMeta[0];
                ColoreContorno = Color.Lerp(da, a, t);
                ConContorno = t < 1f ? _haContornoDa || _haContornoA : _haContornoA;
                _piega = Mathf.Lerp(_piegaDa, _piegaA, t);
            }

            /// <summary>Il centro della testa, nelle coordinate della mappa.</summary>
            public Vector3 CentroTesta => Radice.localPosition + TestaPerno.localPosition;

            /// <summary>Cammina verso un punto a caso vicino al suo posto; arrivata, ne sceglie un altro.</summary>
            public void Passeggia(float dt)
            {
                if (!_haMeta)
                {
                    double angolo = Caso.NextDouble() * 2 * System.Math.PI;
                    double raggio = PostiPersone.RaggioPasseggio * System.Math.Sqrt(Caso.NextDouble());
                    _meta = new Vector2((float)(raggio * System.Math.Cos(angolo)), (float)(raggio * System.Math.Sin(angolo)));
                    _haMeta = true;
                }

                _scarto = Vector2.MoveTowards(_scarto, _meta, VelocitaPasseggio * dt);
                if (_scarto == _meta) _haMeta = false;
            }

            public void Metti()
            {
                Radice.localPosition = Posto + new Vector3(_scarto.x, AltezzaBlocco, _scarto.y);

                // Piegandosi il corpo ruota intorno ai piedi verso -z (avanti) e si abbassa; la testa va avanti e giu'.
                CorpoPerno.localRotation = Quaternion.Euler(-Omino.InclinazionePiegato * _piega, 0f, 0f);
                CorpoPerno.localScale = new Vector3(1f, Mathf.Lerp(1f, Omino.AltezzaCorpoPiegato, _piega), 1f);
                (float y, float z) = Omino.Testa(_piega);
                TestaPerno.localPosition = new Vector3(0f, y, z);
            }
        }

        private Mesh[] _formeCorpo, _formeTesta;
        private Mesh _formaCorpoIntero, _formaContornoCorpo, _formaContornoTesta;

        /// <summary>Un omino: perni di corpo e testa con il loro collider (il clic prende tutti e due), meta' e contorno.</summary>
        private Pedina CreaOmino(Abitante abitante, Material materiale)
        {
            if (_formeCorpo == null)
            {
                const float mezzo = Mathf.PI / 2f;
                _formeCorpo = new[] { FormeMappa.Corpo(-mezzo, mezzo), FormeMappa.Corpo(mezzo, 3f * mezzo) };
                _formeTesta = new[] { FormeMappa.Testa(-mezzo, mezzo), FormeMappa.Testa(mezzo, 3f * mezzo) };
                _formaCorpoIntero = FormeMappa.Corpo(0f, 4f * mezzo);
                _formaContornoCorpo = FormeMappa.Corpo(0f, 4f * mezzo, Omino.SpessoreContorno, true);
                _formaContornoTesta = FormeMappa.Testa(0f, 4f * mezzo, Omino.SpessoreContorno, true);
            }

            var radice = new GameObject($"Abitante {abitante.Id}").transform;
            radice.SetParent(transform, false);

            var corpo = new GameObject("Corpo", typeof(MeshCollider));
            corpo.transform.SetParent(radice, false);
            var collider = corpo.GetComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = _formaCorpoIntero;
            _sottoIlClic[collider] = (true, abitante.Id);

            var testa = new GameObject("Testa", typeof(SphereCollider));
            testa.transform.SetParent(radice, false);
            var sfera = testa.GetComponent<SphereCollider>();
            sfera.radius = Omino.RaggioTesta;
            _sottoIlClic[sfera] = (true, abitante.Id);

            var nuova = new Pedina
            {
                Abitante = abitante,
                Caso = new System.Random(abitante.Id),
                Radice = radice,
                CorpoPerno = corpo.transform,
                TestaPerno = testa.transform
            };
            for (int m = 0; m < 2; m++)
            {
                nuova.Corpo[m] = Forma($"Corpo {m}", _formeCorpo[m], materiale, corpo.transform);
                nuova.Testa[m] = Forma($"Testa {m}", _formeTesta[m], materiale, testa.transform);
            }

            // Il contorno e' piatto (nessuna luce, nessuna ombra): lo stesso colore pieno da ogni lato.
            nuova.ContornoCorpo = Forma("Contorno", _formaContornoCorpo, _materialePiatto, corpo.transform);
            nuova.ContornoTesta = Forma("Contorno", _formaContornoTesta, _materialePiatto, testa.transform);
            foreach (Renderer r in new[] { nuova.ContornoCorpo, nuova.ContornoTesta })
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return nuova;
        }

        private static Renderer Forma(string nome, Mesh forma, Material materiale, Transform genitore)
        {
            var oggetto = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            oggetto.transform.SetParent(genitore, false);
            oggetto.GetComponent<MeshFilter>().sharedMesh = forma;
            var r = oggetto.GetComponent<MeshRenderer>();
            r.sharedMaterial = materiale;
            return r;
        }
    }
}
