using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.Rendering;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno, seconda parte: gli edifici di legno (<see cref="EdificiDiLegno"/>) sopra quelli di oggi. I pezzi di
    /// oggi restano (spenti) e tengono i collider: caselle, clic e menu del lotto funzionano come prima. Dove l'edificio
    /// starebbe davanti alla gente (secondo da dove guarda la telecamera) si tolgono i piani di sopra; col mouse
    /// sopra si rivede intero, un po' trasparente. [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        /// <summary>Quanto si vede l'edificio intero col mouse sopra, quando i piani di sopra coprirebbero la gente.</summary>
        public const float OpacitaSotto = 0.45f;

        private sealed class LegnoEdificio
        {
            public GameObject Oggetto;
            public Transform Radice;
            public MeshFilter FBasso, FAlto, FCoperchio;
            public MeshRenderer Basso, Alto, Coperchio;
            public readonly List<Renderer> Vecchi = new List<Renderer>();
            public readonly List<(Transform Pezzo, float Y)> Lampeggianti = new List<(Transform, float)>();
            public Func<bool, EdificioDiLegno> Fabbrica;
            public string Chiave;
            public bool? Piccolo;
            public EdificioDiLegno Fatto;
            public int Isolato, Lotto;
            public bool Acceso;
            public bool Visto; // era acceso all'aggiornamento di prima (per i movimenti)
            public Func<Renderer, bool> Vecchio;
        }

        private readonly Dictionary<GameObject, LegnoEdificio> _legnoEdifici = new Dictionary<GameObject, LegnoEdificio>();
        private readonly Dictionary<(string, bool), (EdificioDiLegno Fatto, Mesh Basso, Mesh Alto, Mesh Coperchio)> _formeEdifici =
            new Dictionary<(string, bool), (EdificioDiLegno, Mesh, Mesh, Mesh)>();
        private Material _materialeTrasparente;
        private Selezione _selezioneLegno;

        /// <summary>Registra come fare in legno un edificio appena creato (con <see cref="CreaEdificio"/>).</summary>
        private void RegistraLegno(GameObject oggetto, int isolato, int lotto, string chiave, Func<bool, EdificioDiLegno> fabbrica,
            Func<Renderer, bool> vecchio = null)
        {
            _legnoEdifici[oggetto] = new LegnoEdificio
            {
                Oggetto = oggetto, Fabbrica = fabbrica, Chiave = chiave, Isolato = isolato, Lotto = lotto, Vecchio = vecchio ?? (r => r.name == "pezzo")
            };
        }

        /// <summary>Un edificio vero: il programma della bozza se c'e', altrimenti il suo pezzo intagliato (T70).</summary>
        private static Func<bool, EdificioDiLegno> LegnoDi(TipoEdificio tipo, EdificiSullaMappa.Stato stato, bool meta = false) =>
            piccolo => stato == EdificiSullaMappa.Stato.Cantiere
                ? EdificiDiLegno.InCantiere(tipo, piccolo, meta)
                : EdificiDiLegno.DelTipo(tipo, piccolo, stato == EdificiSullaMappa.Stato.Chiuso)
                  ?? EdificiDiLegno.Intagliato(tipo, piccolo, stato == EdificiSullaMappa.Stato.Chiuso);

        /// <summary>T70: il cantiere va avanti (a meta' lavori si vede mezzo edificio): cambia la forma, non l'oggetto.</summary>
        private void AggiornaForma(GameObject oggetto, string chiave, Func<bool, EdificioDiLegno> fabbrica)
        {
            if (!_legnoEdifici.TryGetValue(oggetto, out LegnoEdificio l) || l.Chiave == chiave) return;
            l.Chiave = chiave;
            l.Fabbrica = fabbrica;
            l.Piccolo = null;
        }

        /// <summary>Un'attivita' su una casella: negozio, mercato, bottega, officina; sul marciapiede e in cantiere i pezzi di oggi.</summary>
        private static Func<bool, EdificioDiLegno> LegnoDi(Ramo ramo, int livello, EdificiSullaMappa.Stato stato, int padrone, bool meta = false)
        {
            return _ =>
            {
                if (stato == EdificiSullaMappa.Stato.Cantiere) return EdificiDiLegno.InCantiere(ramo, livello, meta);
                EdificiDiLegno.Programma programma = EdificiDiLegno.DiAttivita(ramo, livello);
                if (programma == null)
                    return EdificiDiLegno.SulMarciapiede(ramo, stato == EdificiSullaMappa.Stato.Chiuso, Rgba.Hex(padrone >= 0 ? padrone : EdificiSullaMappa.BandieraNessuno));
                return EdificiDiLegno.DellAttivita(programma, ramo, livello, stato == EdificiSullaMappa.Stato.Chiuso,
                    Rgba.Hex(padrone >= 0 ? padrone : EdificiSullaMappa.BandieraNessuno));
            };
        }

        private (EdificioDiLegno Fatto, Mesh Basso, Mesh Alto, Mesh Coperchio) FormaEdificio(LegnoEdificio l, bool piccolo)
        {
            if (_formeEdifici.TryGetValue((l.Chiave, piccolo), out var f)) return f;
            EdificioDiLegno e = l.Fabbrica(piccolo);
            f = (e, MeshDiLegno(e.Basso, $"{l.Chiave} basso"), e.Alto != null ? MeshDiLegno(e.Alto, $"{l.Chiave} alto") : null,
                e.Coperchio != null ? MeshDiLegno(e.Coperchio, $"{l.Chiave} coperchio") : null);
            _formeEdifici[(l.Chiave, piccolo)] = f;
            return f;
        }

        private MeshRenderer Parte(Transform radice, string nome, out MeshFilter filtro)
        {
            var o = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(radice, false);
            filtro = o.GetComponent<MeshFilter>();
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialeLegno;
            r.shadowCastingMode = ShadowCastingMode.On;
            return r;
        }

        /// <summary>Dopo ogni aggiornamento degli edifici: accende o spegne il legno, sceglie la forma (piccolo o no).</summary>
        private void AggiornaLegnoEdifici()
        {
            if (MaterialeLegno == null) return;
            // Come le persone (AggiornaLegno, che viene dopo): la scelta del menu, non lo stato di prima.
            bool legno = MappaDiLegno.Accesa;
            var comparsi = new List<LegnoEdificio>();
            var spariti = new List<LegnoEdificio>();
            foreach (LegnoEdificio l in _legnoEdifici.Values)
            {
                if (l.Oggetto == null) continue;
                bool attivo = l.Oggetto.activeSelf;
                bool acceso = legno && attivo;
                if (acceso && l.Radice == null)
                {
                    l.Radice = new GameObject("Legno").transform;
                    l.Radice.SetParent(l.Oggetto.transform, false);
                    l.Basso = Parte(l.Radice, "Legno: piano terra", out l.FBasso);
                    l.Alto = Parte(l.Radice, "Legno: di sopra", out l.FAlto);
                    l.Coperchio = Parte(l.Radice, "Legno: coperchio", out l.FCoperchio);
                    foreach (Renderer r in l.Oggetto.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.transform.IsChildOf(l.Radice)) continue;
                        if (_lampeggianti.Contains(r))
                        {
                            l.Lampeggianti.Add((r.transform, r.transform.localPosition.y));
                            r.GetComponent<MeshFilter>().sharedMesh = Intaglio("cupola", PezziIntagliati.Cupola); // T70: tornita
                        }
                        else if (l.Vecchio(r)) l.Vecchi.Add(r);
                    }
                }

                if (l.Radice == null) continue;
                if (acceso != l.Acceso)
                {
                    l.Acceso = acceso;
                    foreach (Renderer r in l.Vecchi) r.enabled = !acceso;
                    l.Radice.gameObject.SetActive(acceso);
                    if (!acceso)
                        foreach ((Transform t, float y) in l.Lampeggianti)
                            t.localPosition = new Vector3(t.localPosition.x, y, t.localPosition.z);
                }

                bool visto = l.Visto;
                l.Visto = acceso;
                if (legno && _giraOra && _legnoAcceso && visto != acceso) (acceso ? comparsi : spariti).Add(l);
                if (!acceso) continue;
                bool piccolo = Mathf.Abs(l.Oggetto.transform.localScale.x - 1f) > 0.01f;
                if (l.Piccolo != piccolo)
                {
                    l.Piccolo = piccolo;
                    var f = FormaEdificio(l, piccolo);
                    l.Fatto = f.Fatto;
                    l.FBasso.sharedMesh = f.Basso;
                    l.FAlto.sharedMesh = f.Alto;
                    l.FCoperchio.sharedMesh = f.Coperchio;
                    l.Radice.localPosition = new Vector3(0f, 0f, f.Fatto.Z);
                    // Il piccolo e' gia' largo la meta': la radice lo schiaccerebbe un'altra volta.
                    l.Radice.localScale = new Vector3(piccolo && f.Fatto.GiaStretto ? 1f / l.Oggetto.transform.localScale.x : 1f, 1f, 1f);
                }
            }

            MuoviEdifici(comparsi, spariti);
        }

        private static bool DiCantiere(LegnoEdificio l) =>
            l.Chiave.Contains("Cantiere") || l.Chiave.Contains("cantiere") || l.Chiave.Contains("lavori") || l.Chiave.Contains("ampliamento");

        /// <summary>
        /// Costruire e demolire: il cantiere si abbassa e l'edificio cade a pezzi; quello demolito vola via e restano le
        /// macerie. Un cambio dello stesso edificio (chiuso, bandiera, livello) avviene subito, senza movimento.
        /// </summary>
        private void MuoviEdifici(List<LegnoEdificio> comparsi, List<LegnoEdificio> spariti)
        {
            foreach (LegnoEdificio l in spariti)
            {
                LegnoEdificio nuovo = comparsi.Find(c => c.Isolato == l.Isolato && c.Lotto == l.Lotto);
                bool demolito = nuovo != null && nuovo.Chiave.StartsWith("macerie");
                if (DiCantiere(l)) FaiSparire(l, true);
                else if (nuovo == null || demolito) FaiSparire(l, false);
            }

            foreach (LegnoEdificio l in comparsi)
            {
                LegnoEdificio vecchio = spariti.Find(c => c.Isolato == l.Isolato && c.Lotto == l.Lotto);
                if (DiCantiere(l)) FaiComparire(l, true, 0f);
                else if (l.Chiave.StartsWith("macerie")) FaiComparire(l, true, vecchio != null ? MovimentiDiLegno.DurataVolo * 0.6f : 0f);
                else if (vecchio == null || DiCantiere(vecchio)) FaiComparire(l, false, vecchio != null ? MovimentiDiLegno.DurataCantiere : 0f);
            }
        }

        /// <summary>Ogni fotogramma: i piani di sopra via dove coprirebbero la gente; col mouse sopra, interi e trasparenti.</summary>
        private void MettiLegnoEdifici(Camera camera)
        {
            if (!_legnoAcceso || camera == null) return;
            if (_selezioneLegno == null) _selezioneLegno = GetComponent<Selezione>();
            int? isolatoSotto = _selezioneLegno != null ? _selezioneLegno.SottoIsolato : null;
            int? lottoSotto = _selezioneLegno != null ? _selezioneLegno.SottoLotto : null;
            Vector3 avanti = transform.InverseTransformDirection(camera.transform.forward);
            var piano = new Vector2(avanti.x, avanti.z);
            if (piano.sqrMagnitude > 1e-6f) piano.Normalize();

            foreach (LegnoEdificio l in _legnoEdifici.Values)
            {
                if (!l.Acceso || l.Fatto == null || l.Oggetto == null || !l.Oggetto.activeInHierarchy) continue;
                bool conPiani = l.FAlto.sharedMesh != null;
                // Davanti alla gente: la telecamera guarda dall'edificio verso il centro dell'isolato.
                Vector3 qui = l.Oggetto.transform.localPosition + l.Oggetto.transform.localRotation * new Vector3(0f, 0f, l.Fatto.Z);
                Vector3 centro = CentroIsolato(l.Isolato);
                var verso = new Vector2(centro.x - qui.x, centro.z - qui.z);
                bool davanti = conPiani && verso.sqrMagnitude > 1e-4f && Vector2.Dot(piano, verso.normalized) > 0.15f;
                bool sotto = isolatoSotto == l.Isolato && lottoSotto == l.Lotto;
                l.Basso.enabled = true;
                l.Alto.enabled = conPiani && (!davanti || sotto);
                l.Coperchio.enabled = conPiani && davanti && !sotto;
                bool trasparente = davanti && sotto;
                if (trasparente)
                {
                    if (_materialeTrasparente == null) _materialeTrasparente = Trasparente(MaterialeLegno);
                    if (l.Alto.sharedMaterial != _materialeTrasparente)
                    {
                        l.Alto.sharedMaterial = _materialeTrasparente;
                        l.Alto.shadowCastingMode = ShadowCastingMode.Off;
                        TingiAlto(l, OpacitaSotto);
                    }
                }
                else if (l.Alto.sharedMaterial != MaterialeLegno)
                {
                    l.Alto.sharedMaterial = MaterialeLegno;
                    l.Alto.shadowCastingMode = ShadowCastingMode.On;
                    TingiAlto(l, 1f);
                }

                // Il lampeggiante sul tetto che si vede.
                float tetto = l.Coperchio.enabled ? l.Fatto.TettoBasso : l.Fatto.Tetto;
                foreach ((Transform t, float _) in l.Lampeggianti)
                    t.localPosition = new Vector3(t.localPosition.x, tetto + t.localScale.y / 2f, t.localPosition.z);
            }
        }

        private void TingiAlto(LegnoEdificio l, float alfa)
        {
            Color c = _partita != null && _partita.AlBuio(l.Isolato) ? ColoreAlBuio : Color.white;
            c.a = alfa;
            Colora(l.Alto, c);
        }

        /// <summary>Il legno trasparente: lo stesso materiale, mescolato con quello che c'e' dietro.</summary>
        private static Material Trasparente(Material legno)
        {
            var m = new Material(legno) { name = "Legno trasparente", renderQueue = (int)RenderQueue.Transparent };
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, OpacitaSotto));
            return m;
        }

        private void SvuotaLegnoEdifici() => _legnoEdifici.Clear();
    }
}
