using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La targa di un isolato (T20), sulla strada davanti allo spigolo verso la telecamera: numero, barra (da sinistra
    /// chi sta con te, da destra chi sta col rivale; pieno chi sta con la parte, chiaro chi e' almeno a meta' soglia),
    /// tacca della conquista dal lato di chi e' avanti, freccia della differenza, divisi, uomini, pizzo, difesa,
    /// tutto su una riga. T35: la qualita' della vita in un ovale chiaro, con una freccetta aperta se il numero e'
    /// cambiato dall'ultimo scatto (diversa dalla freccia piena delle persone).
    /// Bordo del colore di chi tiene l'isolato. Con il mouse sull'isolato o sulla targa diventa semitrasparente.
    /// </summary>
    public sealed class Targa : VisualElement
    {
        /// <summary>Quanto resta visibile quando il mouse e' sull'isolato o sulla targa (da provare).</summary>
        public const float Trasparente = 0.3f;

        private static readonly Color Chiaro = new Color(1f, 1f, 1f, 0.42f);
        private static readonly Color SenzaPadrone = new Color(0.33f, 0.45f, 0.43f);

        private readonly Label _numero, _differenza, _divisi, _uominiTuoi, _uominiRivale, _incerti;
        private readonly Label _dubbio; // rivale vivo 3: "?" sui due isolati della voce
        private readonly VisualElement _tePieno, _teChiaro, _luiPieno, _luiChiaro, _tacca;
        private readonly Segno _freccia, _mezzoMezzo;
        private readonly VisualElement _simboli, _divisiBlocco, _uominiTuoiBlocco, _uominiRivaleBlocco;
        private readonly Icona _pizzo, _difesa, _affidato;
        private readonly VisualElement _qualitaBlocco;
        private readonly Label _qualita;
        private readonly Segno _frecciaQualita;

        /// <summary>Parte 1: il valore della vista, la sua freccia e la nota; l'allarme; gli alberelli della voce.</summary>
        private readonly VisualElement _vistaBlocco, _alberi;
        private readonly Label _valoreVista, _notaVista, _allarme;
        private readonly Segno _frecciaVista;
        private readonly Segno[] _alberelli = new Segno[2];
        private bool _qualitaNellaVista = true;

        /// <summary>Parte 4: la richiesta degli abitanti, con le settimane che restano. T59: l'icona della cosa chiesta
        /// (la stessa del menu di costruzione) e "8 sett."; prende il mouse per il riquadro al passaggio.</summary>
        private readonly VisualElement _richiesta;
        private readonly Label _settimaneRichiesta;
        private Icona _iconaRichiesta;
        private TipoAzione? _tipoRichiesta;

        /// <summary>T59: la richiesta sotto il mouse ha il riquadro e il clic (assegnati da chi crea le targhe).</summary>
        public VisualElement Richiesta => _richiesta;
        private DatiTarga _ultimi;

        /// <summary>Fermento 4: i voti dell'isolato, in campagna e dopo il voto.</summary>
        private readonly Label _voti;

        public int Isolato { get; }

        public Targa(int isolato)
        {
            Isolato = isolato;
            AddToClassList("targa");

            VisualElement riga = Blocco("riga", "riga-centrata");
            _numero = Testo(isolato.ToString(), "targa-numero");
            riga.Add(_numero);

            VisualElement barra = Blocco("targa-barra");
            _tePieno = Parte(barra, Colori.TuSeguaci);
            _teChiaro = Parte(barra, Colori.TuSeguaci * Chiaro);
            _luiPieno = Parte(barra, Colori.RivaleSeguaci);
            _luiChiaro = Parte(barra, Colori.RivaleSeguaci * Chiaro);
            _tacca = Blocco("targa-tacca");
            barra.Add(_tacca);
            riga.Add(barra);

            _freccia = new Segno();
            riga.Add(_freccia);
            _differenza = Testo("", "targa-piccolo");
            riga.Add(_differenza);

            _qualitaBlocco = Blocco("riga", "riga-centrata", "targa-qualita");
            _qualita = Testo("", "targa-qualita-numero");
            _qualitaBlocco.Add(_qualita);
            _frecciaQualita = new Segno { Forma = Segno.Tipo.ApertaSu };
            _frecciaQualita.AddToClassList("segno-qualita");
            _qualitaBlocco.Add(_frecciaQualita);
            riga.Add(_qualitaBlocco);

            _vistaBlocco = Blocco("riga", "riga-centrata", "targa-vista");
            _valoreVista = Testo("", "targa-vista-numero");
            _vistaBlocco.Add(_valoreVista);
            _frecciaVista = new Segno { Forma = Segno.Tipo.Su };
            _vistaBlocco.Add(_frecciaVista);
            _notaVista = Testo("", "targa-vista-nota");
            _vistaBlocco.Add(_notaVista);
            riga.Add(_vistaBlocco);
            _allarme = Testo("!", "targa-allarme");
            riga.Add(_allarme);
            _alberi = Blocco("riga", "riga-centrata");
            for (int i = 0; i < _alberelli.Length; i++)
            {
                _alberelli[i] = new Segno { Forma = Segno.Tipo.Albero };
                _alberelli[i].AddToClassList("segno-albero");
                _alberi.Add(_alberelli[i]);
            }

            riga.Add(_alberi);
            Elementi.Mostra(_vistaBlocco, false);
            Elementi.Mostra(_allarme, false);
            Elementi.Mostra(_alberi, false);
            Add(riga);

            // I simboli sulla stessa riga del numero: una targa bassa copre meno le persone dell'isolato dietro.
            _simboli = Blocco("riga", "riga-centrata", "targa-simboli");
            _divisiBlocco = Blocco("riga", "riga-centrata");
            _mezzoMezzo = new Segno { Forma = Segno.Tipo.MezzoMezzo };
            _divisiBlocco.Add(_mezzoMezzo);
            _divisi = Testo("", "targa-piccolo");
            _divisiBlocco.Add(_divisi);
            _simboli.Add(_divisiBlocco);
            _incerti = Testo("", "targa-piccolo", "targa-incerti"); // fermento 3c: "2?" quanti non si sa da che parte stanno
            _simboli.Add(_incerti);
            _dubbio = Testo("?", "targa-dubbio");
            Elementi.Mostra(_dubbio, false);
            _simboli.Add(_dubbio);
            _uominiTuoiBlocco = Uomini(Colori.TuSeguaci, out _uominiTuoi);
            _uominiRivaleBlocco = Uomini(Colori.RivaleSeguaci, out _uominiRivale);
            _simboli.Add(_uominiTuoiBlocco);
            _simboli.Add(_uominiRivaleBlocco);
            _pizzo = new Icona(TipoAzione.ChiedereIlPizzo);
            _pizzo.AddToClassList("targa-icona");
            _difesa = new Icona(TipoAzione.OrganizzareLaDifesa);
            _difesa.AddToClassList("targa-icona");
            _simboli.Add(_pizzo);
            _simboli.Add(_difesa);
            _affidato = new Icona(TipoAzione.Affidare); // T61
            _affidato.AddToClassList("targa-icona");
            _simboli.Add(_affidato);
            riga.Add(_simboli);
            _richiesta = Blocco("riga", "riga-centrata", "targa-richiesta");
            _settimaneRichiesta = Testo("", "targa-richiesta-settimane");
            _richiesta.Add(_settimaneRichiesta);
            Elementi.Mostra(_richiesta, false);
            riga.Add(_richiesta);
            _voti = Testo("", "targa-piccolo", "targa-voti");
            Elementi.Mostra(_voti, false);
            riga.Add(_voti);

            // Non prende i clic: la selezione la trova con TargaSotto, dopo le persone (una persona sotto ha la precedenza).
            this.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            _richiesta.pickingMode = PickingMode.Position; // T59: la richiesta si spiega al passaggio
        }

        private static VisualElement Parte(VisualElement barra, Color colore)
        {
            VisualElement parte = Blocco("targa-parte");
            parte.style.backgroundColor = colore;
            barra.Add(parte);
            return parte;
        }

        private static VisualElement Uomini(Color colore, out Label numero)
        {
            VisualElement blocco = Blocco("riga", "riga-centrata");
            var segno = new Segno { Forma = Segno.Tipo.Uomo };
            segno.style.color = colore;
            blocco.Add(segno);
            numero = Testo("", "targa-piccolo");
            blocco.Add(numero);
            return blocco;
        }

        /// <summary>Parte 4: il segno della richiesta (null: nessuna). T59: l'icona di cio' che chiedono e le settimane.</summary>
        public void MostraRichiesta(TipoAzione? icona, string settimane)
        {
            bool c = icona.HasValue && settimane != null;
            Elementi.Mostra(_richiesta, c);
            if (!c) return;
            if (_tipoRichiesta != icona)
            {
                _iconaRichiesta?.RemoveFromHierarchy();
                _iconaRichiesta = new Icona(icona.Value);
                _iconaRichiesta.AddToClassList("targa-icona");
                _richiesta.Insert(0, _iconaRichiesta);
                _tipoRichiesta = icona;
            }

            if (_settimaneRichiesta.text != settimane) _settimaneRichiesta.text = settimane;
        }

        /// <summary>T59: le settimane mostrate sulla richiesta ("8 sett."), null senza (per i test).</summary>
        public string TestoRichiesta => _richiesta.style.display == DisplayStyle.None ? null : _settimaneRichiesta.text;

        public void Mostra(DatiTarga d)
        {
            float su = Mathf.Max(1, d.Abitanti);
            float tePieno = 100f * d.ConTe / su, teChiaro = 100f * d.VersoTe / su;
            float luiPieno = 100f * d.ColRivale / su, luiChiaro = 100f * d.VersoRivale / su;
            Metti(_tePieno, 0f, tePieno, false);
            Metti(_teChiaro, tePieno, teChiaro, false);
            Metti(_luiPieno, 0f, luiPieno, true);
            Metti(_luiChiaro, luiPieno, luiChiaro, true);
            bool rivaleAvanti = d.Avanti == IdFazione.Rivale;
            _tacca.style.left = Length.Percent(rivaleAvanti ? 100 - d.PercentualeTacca : d.PercentualeTacca);

            Color bordo = d.TenutoDa == IdFazione.Giocatore ? Colori.TuSeguaci : d.TenutoDa == IdFazione.Rivale ? Colori.RivaleSeguaci : SenzaPadrone;
            style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = bordo;

            bool cambio = d.Differenza != 0;
            Elementi.Mostra(_freccia, cambio);
            Elementi.Mostra(_differenza, cambio);
            if (cambio)
            {
                _freccia.Forma = d.Differenza > 0 ? Segno.Tipo.Su : Segno.Tipo.Giu;
                _freccia.style.color = d.Differenza > 0 ? Colori.TuSeguaci : Colori.RivaleSeguaci;
                _freccia.MarkDirtyRepaint();
                _differenza.text = d.Differenza > 0 ? $"+{d.Differenza}" : d.Differenza.ToString();
            }

            _ultimi = d;
            Elementi.Mostra(_qualitaBlocco, d.Qualita.HasValue && _qualitaNellaVista);
            if (d.Qualita.HasValue)
            {
                _qualita.text = d.Qualita.Value.ToString();
                Elementi.Mostra(_frecciaQualita, d.CambioQualita != 0);
                _frecciaQualita.Forma = d.CambioQualita > 0 ? Segno.Tipo.ApertaSu : Segno.Tipo.ApertaGiu;
                _frecciaQualita.MarkDirtyRepaint();
            }

            Elementi.Mostra(_divisiBlocco, d.Divisi > 0);
            _divisi.text = d.Divisi.ToString();
            Elementi.Mostra(_incerti, d.Incerti > 0);
            Elementi.Mostra(_dubbio, d.Dubbio);
            _incerti.text = $"{d.Incerti}?";
            Elementi.Mostra(_uominiTuoiBlocco, d.UominiTuoi > 0);
            _uominiTuoi.text = d.UominiTuoi.ToString();
            Elementi.Mostra(_uominiRivaleBlocco, d.UominiRivale > 0);
            _uominiRivale.text = d.UominiRivale.ToString();
            Elementi.Mostra(_pizzo, d.Pizzo);
            _pizzo.style.color = d.TenutoDa == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;
            _pizzo.MarkDirtyRepaint();
            Elementi.Mostra(_difesa, d.DifesaTua || d.DifesaRivale);
            _difesa.style.color = d.DifesaTua ? Colori.TuSeguaci : Colori.RivaleSeguaci;
            _difesa.MarkDirtyRepaint();
            Elementi.Mostra(_affidato, d.Affidato.HasValue);
            _affidato.style.color = d.Affidato == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;
            _affidato.MarkDirtyRepaint();
            Elementi.Mostra(_voti, d.Voti != null);
            if (d.Voti != null && _voti.text != d.Voti) _voti.text = d.Voti;
            Elementi.Mostra(_simboli, d.Divisi > 0 || d.Incerti > 0 || d.UominiTuoi > 0 || d.UominiRivale > 0 || d.Pizzo || d.DifesaTua || d.DifesaRivale
                                     || d.Affidato.HasValue);
        }

        /// <summary>
        /// Parte 1: quello che la vista aggiunge. Il numero della qualita' resta solo nelle viste Potere e Qualita'; gli
        /// alberelli, nel colore di chi ha portato la voce di un parco, in tutte.
        /// </summary>
        public void MostraVista(DatiVistaTarga v, bool qualita)
        {
            if (_qualitaNellaVista != qualita)
            {
                _qualitaNellaVista = qualita;
                if (_ultimi != null) Elementi.Mostra(_qualitaBlocco, _ultimi.Qualita.HasValue && qualita);
            }

            bool valore = v.Valore.Length > 0 || v.Nota.Length > 0;
            Elementi.Mostra(_vistaBlocco, valore);
            Elementi.Mostra(_valoreVista, v.Valore.Length > 0);
            _valoreVista.text = v.Valore;
            Elementi.Mostra(_frecciaVista, v.Verso != 0);
            _frecciaVista.Forma = v.Verso > 0 ? Segno.Tipo.Su : Segno.Tipo.Giu;
            _frecciaVista.style.color = v.Verso > 0 ? Colori.TuSeguaci : Colori.Rancore;
            _frecciaVista.MarkDirtyRepaint();
            Elementi.Mostra(_notaVista, v.Nota.Length > 0);
            _notaVista.text = v.Nota;
            Elementi.Mostra(_allarme, v.Allarme);
            Elementi.Mostra(_alberi, v.Voci.Count > 0);
            for (int i = 0; i < _alberelli.Length; i++)
            {
                Elementi.Mostra(_alberelli[i], i < v.Voci.Count);
                if (i >= v.Voci.Count) continue;
                _alberelli[i].style.color = v.Voci[i] == IdFazione.Giocatore ? Colori.TuSeguaci : Colori.RivaleSeguaci;
                _alberelli[i].MarkDirtyRepaint();
            }
        }

        /// <param name="daDestra">La parte del rivale cresce da destra.</param>
        private static void Metti(VisualElement parte, float da, float quanto, bool daDestra)
        {
            parte.style.width = Length.Percent(quanto);
            if (daDestra)
            {
                parte.style.right = Length.Percent(da);
                parte.style.left = StyleKeyword.Auto;
            }
            else
            {
                parte.style.left = Length.Percent(da);
                parte.style.right = StyleKeyword.Auto;
            }
        }

        /// <summary>Semitrasparente con un passaggio morbido (la transizione e' nel foglio di stile).</summary>
        public void Attenua(bool attenua) => style.opacity = attenua ? Trasparente : 1f;
    }

    /// <summary>Piccoli segni disegnati dal codice per la targa: frecce, omino, pallino meta' e meta'.</summary>
    public sealed class Segno : VisualElement
    {
        public enum Tipo { Su, Giu, Uomo, MezzoMezzo, ApertaSu, ApertaGiu, Albero }

        public Tipo Forma { get; set; }

        public Segno()
        {
            AddToClassList("segno");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            Painter2D p = contesto.painter2D;
            float s = Mathf.Min(r.width, r.height);
            Vector2 c = r.center;
            p.fillColor = resolvedStyle.color;
            switch (Forma)
            {
                case Tipo.Su:
                case Tipo.Giu:
                    float v = Forma == Tipo.Su ? -1f : 1f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0, v * s * 0.4f));
                    p.LineTo(c + new Vector2(s * 0.4f, -v * s * 0.3f));
                    p.LineTo(c + new Vector2(-s * 0.4f, -v * s * 0.3f));
                    p.ClosePath();
                    p.Fill();
                    break;
                case Tipo.ApertaSu:
                case Tipo.ApertaGiu:
                    // T35: la freccetta della qualita', aperta e disegnata a tratto.
                    float w = Forma == Tipo.ApertaSu ? -1f : 1f;
                    p.strokeColor = resolvedStyle.color;
                    p.lineWidth = Mathf.Max(1.5f, s * 0.16f);
                    p.lineCap = LineCap.Round;
                    p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-s * 0.38f, -w * s * 0.2f));
                    p.LineTo(c + new Vector2(0, w * s * 0.25f));
                    p.LineTo(c + new Vector2(s * 0.38f, -w * s * 0.2f));
                    p.Stroke();
                    break;
                case Tipo.Uomo:
                    p.BeginPath();
                    p.Arc(c + new Vector2(0, -s * 0.22f), s * 0.18f, Angle.Degrees(0), Angle.Degrees(360));
                    p.ClosePath();
                    p.Fill();
                    p.BeginPath();
                    p.Arc(c + new Vector2(0, s * 0.42f), s * 0.34f, Angle.Degrees(180), Angle.Degrees(360));
                    p.ClosePath();
                    p.Fill();
                    break;
                case Tipo.Albero:
                    // Parte 1: l'alberello della voce di un parco: un abete a due piani sul tronco chiaro.
                    p.fillColor = new Color(0.98f, 0.96f, 0.9f);
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-s * 0.09f, s * 0.3f));
                    p.LineTo(c + new Vector2(s * 0.09f, s * 0.3f));
                    p.LineTo(c + new Vector2(s * 0.09f, s * 0.5f));
                    p.LineTo(c + new Vector2(-s * 0.09f, s * 0.5f));
                    p.ClosePath();
                    p.Fill();
                    p.fillColor = resolvedStyle.color;
                    foreach ((float cima, float fondo, float largo) in new[] { (-0.5f, 0.05f, 0.32f), (-0.2f, 0.34f, 0.46f) })
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(0, s * cima));
                        p.LineTo(c + new Vector2(s * largo, s * fondo));
                        p.LineTo(c + new Vector2(-s * largo, s * fondo));
                        p.ClosePath();
                        p.Fill();
                    }

                    break;
                case Tipo.MezzoMezzo:
                    p.fillColor = Colori.TuSeguaci;
                    p.BeginPath();
                    p.Arc(c, s * 0.42f, Angle.Degrees(90), Angle.Degrees(270));
                    p.ClosePath();
                    p.Fill();
                    p.fillColor = Colori.RivaleSeguaci;
                    p.BeginPath();
                    p.Arc(c, s * 0.42f, Angle.Degrees(270), Angle.Degrees(450));
                    p.ClosePath();
                    p.Fill();
                    break;
            }
        }
    }
}
