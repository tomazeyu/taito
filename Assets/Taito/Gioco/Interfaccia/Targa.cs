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

        private readonly Label _numero, _differenza, _divisi, _uominiTuoi, _uominiRivale;
        private readonly VisualElement _tePieno, _teChiaro, _luiPieno, _luiChiaro, _tacca;
        private readonly Segno _freccia, _mezzoMezzo;
        private readonly VisualElement _simboli, _divisiBlocco, _uominiTuoiBlocco, _uominiRivaleBlocco;
        private readonly Icona _pizzo, _difesa;
        private readonly VisualElement _qualitaBlocco;
        private readonly Label _qualita;
        private readonly Segno _frecciaQualita;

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
            Add(riga);

            // I simboli sulla stessa riga del numero: una targa bassa copre meno le persone dell'isolato dietro.
            _simboli = Blocco("riga", "riga-centrata", "targa-simboli");
            _divisiBlocco = Blocco("riga", "riga-centrata");
            _mezzoMezzo = new Segno { Forma = Segno.Tipo.MezzoMezzo };
            _divisiBlocco.Add(_mezzoMezzo);
            _divisi = Testo("", "targa-piccolo");
            _divisiBlocco.Add(_divisi);
            _simboli.Add(_divisiBlocco);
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
            riga.Add(_simboli);

            // Non prende i clic: la selezione la trova con TargaSotto, dopo le persone (una persona sotto ha la precedenza).
            this.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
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

            Elementi.Mostra(_qualitaBlocco, d.Qualita.HasValue);
            if (d.Qualita.HasValue)
            {
                _qualita.text = d.Qualita.Value.ToString();
                Elementi.Mostra(_frecciaQualita, d.CambioQualita != 0);
                _frecciaQualita.Forma = d.CambioQualita > 0 ? Segno.Tipo.ApertaSu : Segno.Tipo.ApertaGiu;
                _frecciaQualita.MarkDirtyRepaint();
            }

            Elementi.Mostra(_divisiBlocco, d.Divisi > 0);
            _divisi.text = d.Divisi.ToString();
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
            Elementi.Mostra(_simboli, d.Divisi > 0 || d.UominiTuoi > 0 || d.UominiRivale > 0 || d.Pizzo || d.DifesaTua || d.DifesaRivale);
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
        public enum Tipo { Su, Giu, Uomo, MezzoMezzo, ApertaSu, ApertaGiu }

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
