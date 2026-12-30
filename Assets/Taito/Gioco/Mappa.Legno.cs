using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno, prima parte: le persone come pedine di legno tornite (<see cref="PersonaDiLegno"/>) e un simbolo di
    /// legno sopra la testa (<see cref="SimboloPersona"/>), al posto degli omini, della stella, del rombo, dell'insegna e
    /// della fascia. Ogni persona si gira sempre verso la telecamera, cosi' il volto si vede in tutte e 4 le viste. Le forme
    /// uguali si fanno una volta e si riusano. Con la voce «Mappa di legno» spenta torna l'aspetto di prima.
    /// [ispirata a: bozza "Paese di legno"]
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Il materiale di legno (shader Taito/Legno); senza, la mappa resta com'era.</summary>
        public Material MaterialeLegno { get; set; }

        /// <summary>Il lato del simbolo, la distanza dalla cima della testa e lo spessore, nel mondo.</summary>
        public const float LatoSimbolo = 0.3f, SopraLaCima = 0.05f, SpessoreSimbolo = 0.06f;

        /// <summary>Quanto dura il giro di chi cambia aspetto (cambia a meta' giro).</summary>
        public const float DurataGiro = 0.5f;

        /// <summary>
        /// Da lontano i simboli si ingrandiscono un po' (correzione 5): a zoom <see cref="ZoomVicino"/> o meno sono di
        /// grandezza 1, a <see cref="ZoomLontano"/> di <see cref="ScalaLontano"/>.
        /// </summary>
        public const float ZoomVicino = 6f, ZoomLontano = 12f, ScalaLontano = 1.5f;

        private sealed class Legno
        {
            public Transform Perno;
            public MeshFilter Filtro;
            public MeshRenderer Corpo;
            public ChiavePersona Chiave, Prossima;
            public PersonaFatta Fatta;
            public bool HaChiave;
            public float Giro = -1f; // < 0: fermo
            public float Attesa; // il giro aspetta (l'uomo in cappotto deve ancora arrivare)
            public IdFazione? Piega; // a chi si piega: chi comincia a piegarsi riceve l'uomo in cappotto

            public MeshFilter FiltroSimbolo;
            public MeshRenderer Simbolo;
            public SegnoPersona Segno;
            public bool SimboloVisibile;
            public float AltezzaSimbolo; // il centro del simbolo, sopra i piedi
        }

        private readonly Dictionary<int, Legno> _legnoDi = new Dictionary<int, Legno>();
        private readonly Dictionary<ChiavePersona, (Mesh Mesh, PersonaFatta Fatta)> _formePersone = new Dictionary<ChiavePersona, (Mesh, PersonaFatta)>();
        private readonly Dictionary<SegnoPersona, Mesh> _formeSimboli = new Dictionary<SegnoPersona, Mesh>();
        private readonly Dictionary<string, HashSet<int>> _simboliNascosti = new Dictionary<string, HashSet<int>>();
        private Material _materialeSimboli;
        private bool _legnoAcceso;

        /// <summary>Le persone sono di legno adesso (la voce e' accesa e c'e' il materiale).</summary>
        public bool LegnoAcceso => _legnoAcceso;

        /// <summary>Quante forme diverse di persone e di simboli sono state fatte (per le misure).</summary>
        public (int Persone, int Simboli) FormeFatte => (_formePersone.Count, _formeSimboli.Count);

        /// <summary>
        /// Mentre i numeri di un'azione (T66) o di un ordine appena dato stanno sopra queste persone, i loro simboli si
        /// nascondono: <paramref name="chi"/> dice chi mostra i numeri (anteprima, gruppo, ordine); null o vuoto li rimostra.
        /// </summary>
        public void NascondiSimboli(string chi, IEnumerable<int> ids)
        {
            if (!_simboliNascosti.TryGetValue(chi, out HashSet<int> nascosti)) _simboliNascosti[chi] = nascosti = new HashSet<int>();
            nascosti.Clear();
            if (ids != null) nascosti.UnionWith(ids);
        }

        private bool SimboloNascosto(int id)
        {
            foreach (HashSet<int> nascosti in _simboliNascosti.Values)
                if (nascosti.Contains(id)) return true;
            return false;
        }

        private void CostruisciLegno()
        {
            if (MaterialeLegno == null) return;
            if (_materialeSimboli == null)
            {
                _materialeSimboli = new Material(MaterialeLegno) { name = "Legno dei simboli" };
                _materialeSimboli.SetFloat("_Luce", 0.7f);
                _materialeSimboli.SetFloat("_Piede", 0f);
                _materialeSimboli.SetFloat("_Venature", 0.6f);
            }

            foreach (Pedina pedina in _pedine)
            {
                var corpo = new GameObject("Legno", typeof(MeshFilter), typeof(MeshRenderer));
                corpo.transform.SetParent(pedina.Radice, false);
                var simbolo = new GameObject($"Simbolo {pedina.Abitante.Id}", typeof(MeshFilter), typeof(MeshRenderer));
                simbolo.transform.SetParent(transform, false);
                var legno = new Legno
                {
                    Perno = corpo.transform,
                    Filtro = corpo.GetComponent<MeshFilter>(),
                    Corpo = corpo.GetComponent<MeshRenderer>(),
                    FiltroSimbolo = simbolo.GetComponent<MeshFilter>(),
                    Simbolo = simbolo.GetComponent<MeshRenderer>()
                };
                legno.Corpo.sharedMaterial = MaterialeLegno;
                legno.Simbolo.sharedMaterial = _materialeSimboli;
                legno.Simbolo.shadowCastingMode = ShadowCastingMode.Off;
                legno.Simbolo.receiveShadows = false;
                corpo.SetActive(false);
                simbolo.SetActive(false);
                _legnoDi[pedina.Abitante.Id] = legno;
            }

            _legnoAcceso = false;
        }

        private void SvuotaLegno()
        {
            _legnoDi.Clear();
            _simboliNascosti.Clear();
            _legnoAcceso = false;
        }

        /// <summary>Le chiavi nuove delle persone e i loro simboli; chi cambia aspetto gira (se c'e' tempo e le animazioni sono accese).</summary>
        private void AggiornaLegno(float durata)
        {
            bool voluto = MappaDiLegno.Accesa && MaterialeLegno != null && _legnoDi.Count > 0;
            if (voluto != _legnoAcceso) Accendi(voluto);
            if (!_legnoAcceso || _partita == null) return;

            bool gira = durata > 0f && Animazioni; // T23: spente, cambia subito
            var piegati = new Dictionary<(int, IdFazione), List<Pedina>>();
            foreach (Pedina pedina in _pedine)
            {
                if (!_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno)) continue;
                Posizione posizione = _partita.PosizioneVista(pedina.Abitante);
                IdFazione? piega = posizione.SiPiega(IdFazione.Rivale) ? IdFazione.Rivale : posizione.SiPiega(IdFazione.Giocatore) ? IdFazione.Giocatore : (IdFazione?)null;
                if (gira && legno.HaChiave && piega.HasValue && piega != legno.Piega)
                {
                    var k = (pedina.Abitante.Isolato, piega.Value);
                    if (!piegati.TryGetValue(k, out List<Pedina> l)) piegati[k] = l = new List<Pedina>();
                    l.Add(pedina);
                }

                legno.Piega = piega;
                bool grigia = Vista == Vista.Paura && !DatiViste.PerPaura(_partita, pedina.Abitante);
                ChiavePersona chiave = PersonaDiLegno.Chiave(_partita, pedina.Abitante, grigia);
                if (!legno.HaChiave || !gira) MettiForma(legno, chiave);
                else if (!chiave.Equals(legno.Chiave) && !(legno.Giro >= 0f && chiave.Equals(legno.Prossima)))
                {
                    legno.Prossima = chiave;
                    legno.Giro = 0f;
                }

                // Il simbolo: niente nella vista Legami e per chi e' grigio nella vista Paura.
                SegnoPersona segno = SimboloPersona.Di(_partita, pedina.Abitante);
                legno.SimboloVisibile = segno.Simbolo != Simbolo.Nessuno && Vista != Vista.Legami && !grigia;
                if (legno.SimboloVisibile && !segno.Equals(legno.Segno))
                {
                    legno.Segno = segno;
                    legno.FiltroSimbolo.sharedMesh = FormaSimbolo(segno);
                }
            }

            foreach (KeyValuePair<(int Isolato, IdFazione Fazione), List<Pedina>> p in piegati) MandaCappotto(p.Key.Isolato, p.Key.Fazione, p.Value);
            MuoviFeste();
        }

        private void MettiForma(Legno legno, ChiavePersona chiave)
        {
            (Mesh mesh, PersonaFatta fatta) = FormaPersona(chiave);
            legno.Chiave = chiave;
            legno.Prossima = chiave;
            legno.HaChiave = true;
            legno.Fatta = fatta;
            legno.Filtro.sharedMesh = mesh;
            legno.AltezzaSimbolo = fatta.Cima + SopraLaCima + LatoSimbolo / 2f;
        }

        /// <summary>Accende o spegne il legno: gli omini di prima e i loro segni si nascondono o tornano.</summary>
        private void Accendi(bool acceso)
        {
            _legnoAcceso = acceso;
            foreach (Pedina pedina in _pedine)
            {
                if (!_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno)) continue;
                legno.Corpo.gameObject.SetActive(acceso);
                if (!acceso)
                {
                    legno.Simbolo.gameObject.SetActive(false);
                    pedina.Radice.localRotation = Quaternion.identity;
                }

                for (int m = 0; m < 2; m++)
                {
                    pedina.Corpo[m].enabled = !acceso;
                    pedina.Testa[m].enabled = !acceso;
                }
            }

            if (!acceso) MuoviIntagliati(Quaternion.identity, Camera.main); // T70: spenti anche loro
            if (!acceso && _partita != null) Aggiorna(0f); // i segni di prima tornano al loro posto
        }

        /// <summary>Dopo i segni di prima: col legno acceso si nascondono (stella, "?", rombo, insegna, fascia, grembiule, borsa).</summary>
        private void NascondiSegniDiPrima()
        {
            if (!_legnoAcceso) return;
            foreach ((Renderer stella, Renderer bordo) in _stelle.Values) { stella.gameObject.SetActive(false); bordo.gameObject.SetActive(false); }
            foreach ((Renderer segno, Renderer bordo) in _incerti.Values) { segno.gameObject.SetActive(false); bordo.gameObject.SetActive(false); }
            foreach ((Renderer rombo, Renderer bordo) in _informatori.Values) { rombo.gameObject.SetActive(false); bordo.gameObject.SetActive(false); }
            foreach (SegniDelLavoro s in _segniLavoro.Values)
                foreach (Renderer r in new[] { s.Grembiule, s.Borsa, s.Insegna, s.PaloInsegna, s.Fascia })
                    r.gameObject.SetActive(false);
            foreach (Pedina pedina in _pedine) pedina.ContornoCorpo.enabled = pedina.ContornoTesta.enabled = false;
        }

        /// <summary>Il colore (scurito o no) della persona di legno: l'azione in mano scurisce chi non e' un bersaglio.</summary>
        private void ColoraLegno(Pedina pedina, bool scuro)
        {
            if (!_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno)) return;
            Colora(legno.Corpo, scuro ? new Color(Attenuati, Attenuati, Attenuati, 1f) : Color.white);
        }

        /// <summary>Ogni fotogramma: le persone si girano verso la telecamera, chi cambia aspetto gira, i simboli seguono.</summary>
        private void MettiLegno(float dt)
        {
            if (MappaDiLegno.Accesa != _legnoAcceso && MaterialeLegno != null && _legnoDi.Count > 0 && _partita != null) Aggiorna(0f);

            if (!_legnoAcceso) return;
            Camera camera = Camera.main;
            Quaternion verso = camera != null ? Quaternion.Inverse(transform.rotation) * camera.transform.rotation : Quaternion.identity;
            var guarda = Quaternion.Euler(0f, verso.eulerAngles.y, 0f);
            float scala = ScalaDeiSimboli(camera);
            MettiLegnoEdifici(camera);
            MettiTavola(dt);
            _oraLegno += dt;
            MuoviIntagliati(guarda, camera); // T70
            MuoviCappotti(dt, guarda);
            MuoviVoli(dt);
            foreach (Pedina pedina in _pedine)
            {
                if (!_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno)) continue;
                pedina.Radice.localRotation = guarda;
                float su = Sollevata(pedina.Abitante.Id);
                if (legno.Attesa > 0f) legno.Attesa -= dt;
                else if (legno.Giro >= 0f)
                {
                    su += Mathf.Sin(Mathf.Clamp01(legno.Giro / DurataGiro) * Mathf.PI) * 0.12f;
                    float prima = legno.Giro;
                    legno.Giro += dt;
                    if (prima < DurataGiro / 2f && legno.Giro >= DurataGiro / 2f) MettiForma(legno, legno.Prossima);
                    if (legno.Giro >= DurataGiro)
                    {
                        legno.Giro = -1f;
                        legno.Perno.localRotation = Quaternion.identity;
                    }
                    else legno.Perno.localRotation = Quaternion.Euler(0f, 360f * Mathf.SmoothStep(0f, 1f, legno.Giro / DurataGiro), 0f);
                }

                legno.Perno.localPosition = Vector3.up * su;
                bool visibile = legno.SimboloVisibile && !SimboloNascosto(pedina.Abitante.Id);
                if (legno.Simbolo.gameObject.activeSelf != visibile) legno.Simbolo.gameObject.SetActive(visibile);
                if (!visibile) continue;
                Transform t = legno.Simbolo.transform;
                float alto = legno.Fatta.Cima + SopraLaCima + LatoSimbolo * (legno.Segno.Grande ? SimboloPersona.ScalaGrande : 1f) * scala / 2f;
                t.localPosition = pedina.Radice.localPosition + Vector3.up * (alto + su);
                t.localRotation = verso;
                t.localScale = Vector3.one * scala;
            }
        }

        /// <summary>Da lontano i simboli crescono un po' (correzione 5), fino a <see cref="ScalaLontano"/>.</summary>
        private static float ScalaDeiSimboli(Camera camera)
        {
            if (camera == null || !camera.orthographic) return 1f;
            return Mathf.Lerp(1f, ScalaLontano, Mathf.InverseLerp(ZoomVicino, ZoomLontano, camera.orthographicSize));
        }

        /// <summary>Col legno: sopra il simbolo (o sopra la testa, se non ne ha). Null: non e' di legno.</summary>
        private Vector3? SopraIlLegno(Pedina pedina)
        {
            if (!_legnoAcceso || !_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno) || legno.Fatta == null) return null;
            float alto = legno.Fatta.Cima;
            if (legno.Simbolo.gameObject.activeSelf)
                alto = legno.Simbolo.transform.localPosition.y - pedina.Radice.localPosition.y
                       + LatoSimbolo * legno.Simbolo.transform.localScale.y * (legno.Segno.Grande ? SimboloPersona.ScalaGrande : 1f) / 2f;
            return pedina.Radice.localPosition + Vector3.up * alto;
        }

        /// <summary>Col legno: il centro della testa, girata verso la telecamera. Null: non e' di legno.</summary>
        private Vector3? TestaDiLegno(Pedina pedina)
        {
            if (!_legnoAcceso || !_legnoDi.TryGetValue(pedina.Abitante.Id, out Legno legno) || legno.Fatta == null) return null;
            P3 c = legno.Fatta.CentroTesta;
            return pedina.Radice.localPosition + pedina.Radice.localRotation * new Vector3(c.X, c.Y, c.Z);
        }

        /// <summary>Col legno: dove sono gli orecchi dei tuoi informatori (il riquadro al passaggio, come prima il rombo).</summary>
        private bool PuntiDegliOrecchi(List<(int Abitante, Vector3 Punto)> punti)
        {
            if (!_legnoAcceso) return false;
            foreach (KeyValuePair<int, Legno> l in _legnoDi)
                if (l.Value.Simbolo.gameObject.activeSelf && l.Value.Segno.Simbolo == Simbolo.Orecchio)
                    punti.Add((l.Key, l.Value.Simbolo.transform.position));
            return true;
        }

        private (Mesh, PersonaFatta) FormaPersona(ChiavePersona chiave)
        {
            if (_formePersone.TryGetValue(chiave, out (Mesh Mesh, PersonaFatta Fatta) fatta)) return fatta;
            PersonaFatta persona = PersonaDiLegno.Costruisci(chiave);
            Mesh mesh = MeshDiLegno(persona.Forma, $"Persona {chiave}");
            _formePersone[chiave] = (mesh, persona);
            return (mesh, persona);
        }

        private Mesh FormaSimbolo(SegnoPersona segno)
        {
            if (_formeSimboli.TryGetValue(segno, out Mesh mesh)) return mesh;
            mesh = MeshDiLegno(SimboloPersona.Forma(segno, LatoSimbolo, SpessoreSimbolo), $"Simbolo {segno}");
            _formeSimboli[segno] = mesh;
            return mesh;
        }

        /// <summary>Una forma di legno come mesh di Unity, con il colore nei vertici.</summary>
        public static Mesh MeshDiLegno(Forma forma, string nome)
        {
            int n = forma.Vertici;
            var posti = new Vector3[n];
            var normali = new Vector3[n];
            var colori = new Color[n];
            for (int i = 0; i < n; i++)
            {
                P3 p = forma.Posti[i], q = forma.Normali[i];
                Rgba c = forma.Colori[i];
                posti[i] = new Vector3(p.X, p.Y, p.Z);
                normali[i] = new Vector3(q.X, q.Y, q.Z);
                colori[i] = new Color(c.R, c.G, c.B, c.A);
            }

            var mesh = new Mesh { name = nome };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = posti;
            mesh.normals = normali;
            mesh.colors = colori;
            mesh.triangles = forma.Triangoli.ToArray();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
