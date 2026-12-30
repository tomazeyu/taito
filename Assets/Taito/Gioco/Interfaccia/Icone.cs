using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Le icone delle 13 azioni (T19): linee semplici disegnate dal codice con il pennello vettoriale di UI Toolkit,
    /// nessun pacchetto. Si disegnano in un quadrato di 24 unita', scalato sull'elemento; il colore e' quello del testo.
    /// T48: ogni azione ha la sua icona (anche quelle dei menu, per la guida); le due del prestito sono diverse;
    /// ridisegnate quelle che si confondevano (Assumere/Licenziare, Reclutare/Portare via, Volantini/Denunciare).
    /// </summary>
    public sealed class Icona : VisualElement
    {
        private readonly TipoAzione _tipo;
        private readonly Carattere? _carattere;
        private readonly TipoPrestito? _prestito;

        /// <summary>T48: la banca o lo strozzino.</summary>
        public Icona(TipoPrestito prestito) : this(TipoAzione.ChiedereUnPrestito)
        {
            _prestito = prestito;
        }

        /// <summary>Fermento 3a: l'icona piccola del carattere di una persona.</summary>
        public Icona(Carattere carattere) : this(TipoAzione.Parlare)
        {
            _carattere = carattere;
        }

        public Icona(TipoAzione tipo)
        {
            _tipo = tipo;
            AddToClassList("icona");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            float s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) / 2f, r.y + (r.height - 24f * s) / 2f);
            Painter2D p = contesto.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.fillColor = resolvedStyle.color;
            p.lineWidth = 2f * s;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            if (_carattere.HasValue) new Pennello(p, o, s).Disegna(_carattere.Value);
            else if (_prestito.HasValue) new Pennello(p, o, s).Disegna(_prestito.Value);
            else new Pennello(p, o, s).Disegna(_tipo);
        }

        /// <summary>Coordinate nel quadrato 24x24.</summary>
        private readonly struct Pennello
        {
            private readonly Painter2D _p;
            private readonly Vector2 _o;
            private readonly float _s;

            public Pennello(Painter2D p, Vector2 o, float s)
            {
                _p = p;
                _o = o;
                _s = s;
            }

            private Vector2 P(float x, float y) => _o + new Vector2(x, y) * _s;

            private void Linea(params float[] xy)
            {
                _p.BeginPath();
                _p.MoveTo(P(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) _p.LineTo(P(xy[i], xy[i + 1]));
                _p.Stroke();
            }

            private void Chiusa(params float[] xy)
            {
                _p.BeginPath();
                _p.MoveTo(P(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) _p.LineTo(P(xy[i], xy[i + 1]));
                _p.ClosePath();
                _p.Stroke();
            }

            private void Cerchio(float x, float y, float raggio, bool pieno = false)
            {
                _p.BeginPath();
                _p.Arc(P(x, y), raggio * _s, Angle.Degrees(0), Angle.Degrees(360));
                _p.ClosePath();
                if (pieno) _p.Fill();
                else _p.Stroke();
            }

            private void ArcoAlto(float x, float y, float raggio)
            {
                _p.BeginPath();
                _p.Arc(P(x, y), raggio * _s, Angle.Degrees(180), Angle.Degrees(360));
                _p.Stroke();
            }

            /// <summary>T35: l'albero dei due parchi, a sinistra.</summary>
            private void Albero()
            {
                Cerchio(9, 9, 5.5f);
                Linea(9, 14.5f, 9, 21);
                Linea(3, 21, 15, 21);
            }

            private void Curva(float x0, float y0, float cx, float cy, float x1, float y1)
            {
                _p.BeginPath();
                _p.MoveTo(P(x0, y0));
                _p.QuadraticCurveTo(P(cx, cy), P(x1, y1));
                _p.Stroke();
            }

            /// <summary>T48: la banca (colonne sotto il frontone) e lo strozzino (la pinna dello squalo sulle onde).</summary>
            public void Disegna(TipoPrestito prestito)
            {
                if (prestito == TipoPrestito.Banca)
                {
                    Chiusa(3, 9, 12, 4, 21, 9);
                    Linea(6, 11, 6, 18);
                    Linea(10, 11, 10, 18);
                    Linea(14, 11, 14, 18);
                    Linea(18, 11, 18, 18);
                    Linea(3, 20.5f, 21, 20.5f);
                    return;
                }

                _p.BeginPath();
                _p.MoveTo(P(5, 15));
                _p.QuadraticCurveTo(P(11, 9), P(16, 3));
                _p.QuadraticCurveTo(P(15, 10), P(18, 15));
                _p.Stroke();
                Linea(2, 19, 6, 17, 10, 19, 14, 17, 18, 19, 22, 17);
            }

            /// <summary>Fermento 3a: cuore con la mano (altruista), scala (ambizioso), nuvola (brontolone), corona (orgoglioso),
            /// nota musicale (festaiolo), porta chiusa (riservato).</summary>
            public void Disegna(Carattere carattere)
            {
                switch (carattere)
                {
                    case Carattere.Altruista: // due mani aperte sotto un cuore
                        Linea(12, 12, 7, 7, 8, 4, 12, 6, 16, 4, 17, 7, 12, 12);
                        Linea(3, 16, 8, 20, 16, 20, 21, 16);
                        break;
                    case Carattere.Ambizioso: // scala che sale con la freccia
                        Linea(3, 21, 9, 21, 9, 15, 15, 15, 15, 9, 21, 9);
                        Linea(17, 3, 21, 3, 21, 7);
                        Linea(13, 11, 21, 3);
                        break;
                    case Carattere.Brontolone: // nuvola con la pioggia
                        Linea(6, 14, 4, 11, 6, 8, 10, 8, 12, 5, 16, 6, 18, 9, 20, 11, 18, 14, 6, 14);
                        Linea(8, 17, 7, 20);
                        Linea(12, 17, 11, 20);
                        Linea(16, 17, 15, 20);
                        break;
                    case Carattere.Orgoglioso: // corona
                        Chiusa(4, 18, 4, 8, 9, 13, 12, 6, 15, 13, 20, 8, 20, 18);
                        Linea(4, 21, 20, 21);
                        break;
                    case Carattere.Festaiolo: // nota musicale
                        Cerchio(8, 18, 3, true);
                        Linea(11, 18, 11, 4, 19, 6, 19, 10, 11, 8);
                        break;
                    case Carattere.Riservato: // porta chiusa
                        Chiusa(6, 3, 18, 3, 18, 21, 6, 21);
                        Cerchio(15, 12, 1, true);
                        Linea(3, 21, 21, 21);
                        break;
                }
            }

            public void Disegna(TipoAzione tipo)
            {
                switch (tipo)
                {
                    case TipoAzione.Parlare: // fumetto
                        Chiusa(4, 5, 20, 5, 20, 15, 11, 15, 7, 19, 7, 15, 4, 15);
                        break;
                    case TipoAzione.Assemblea: // tre persone
                        Cerchio(12, 8, 2.5f);
                        ArcoAlto(12, 17, 4.5f);
                        Cerchio(5, 10, 2f);
                        ArcoAlto(5, 18, 3.5f);
                        Cerchio(19, 10, 2f);
                        ArcoAlto(19, 18, 3.5f);
                        break;
                    case TipoAzione.Aiutare: // cuore
                        _p.BeginPath();
                        _p.MoveTo(P(12, 20));
                        _p.BezierCurveTo(P(2, 13), P(3, 4), P(12, 8));
                        _p.BezierCurveTo(P(21, 4), P(22, 13), P(12, 20));
                        _p.ClosePath();
                        _p.Stroke();
                        break;
                    case TipoAzione.ChiedereAUnMilitante: // megafono
                        Chiusa(4, 10, 8, 10, 18, 5, 18, 19, 8, 14, 4, 14);
                        Linea(8, 14, 9, 19);
                        break;
                    case TipoAzione.OrganizzareLaDifesa: // scudo
                        _p.BeginPath();
                        _p.MoveTo(P(12, 3));
                        _p.LineTo(P(20, 6));
                        _p.BezierCurveTo(P(20, 14), P(17, 18), P(12, 21));
                        _p.BezierCurveTo(P(7, 18), P(4, 14), P(4, 6));
                        _p.ClosePath();
                        _p.Stroke();
                        break;
                    case TipoAzione.Denunciare: // T48: cartello di pericolo con il punto esclamativo
                        Chiusa(12, 3, 22, 20, 2, 20);
                        Linea(12, 9, 12, 14);
                        Cerchio(12, 17, 1.1f, true);
                        break;
                    case TipoAzione.Reclutare: // persona e piu'
                        Cerchio(9, 8, 3);
                        ArcoAlto(9, 19, 6);
                        Linea(19, 6, 19, 12);
                        Linea(16, 9, 22, 9);
                        break;
                    case TipoAzione.Presidiare: // bandiera
                        Linea(6, 21, 6, 3);
                        Chiusa(6, 4, 18, 4, 15, 8, 18, 12, 6, 12);
                        break;
                    case TipoAzione.Intimidire: // occhio e sopracciglio
                        _p.BeginPath();
                        _p.MoveTo(P(3, 13));
                        _p.QuadraticCurveTo(P(12, 5), P(21, 13));
                        _p.QuadraticCurveTo(P(12, 21), P(3, 13));
                        _p.Stroke();
                        Cerchio(12, 13, 2.2f, true);
                        Linea(5, 6, 11, 8);
                        Linea(19, 6, 13, 8);
                        break;
                    case TipoAzione.ChiedereIlPizzo: // pila di monete
                        Cerchio(12, 6, 5);
                        Linea(7, 6, 7, 17);
                        Linea(17, 6, 17, 17);
                        _p.BeginPath();
                        _p.Arc(P(12, 17), 5 * _s, Angle.Degrees(0), Angle.Degrees(180));
                        _p.Stroke();
                        _p.BeginPath();
                        _p.Arc(P(12, 11.5f), 5 * _s, Angle.Degrees(0), Angle.Degrees(180));
                        _p.Stroke();
                        break;
                    case TipoAzione.TogliereIlPizzo: // T72: la pila di monete barrata
                        Cerchio(12, 6, 5);
                        Linea(7, 6, 7, 17);
                        Linea(17, 6, 17, 17);
                        _p.BeginPath();
                        _p.Arc(P(12, 17), 5 * _s, Angle.Degrees(0), Angle.Degrees(180));
                        _p.Stroke();
                        Linea(4, 21, 20, 3);
                        break;
                    case TipoAzione.PunizioneEsemplare: // fulmine
                        Chiusa(13, 2, 5, 13, 11, 13, 9, 22, 19, 9, 13, 9);
                        break;
                    case TipoAzione.ComprareIlSilenzio: // altoparlante barrato
                        Chiusa(3, 9, 7, 9, 12, 5, 12, 19, 7, 15, 3, 15);
                        Linea(15, 9, 21, 15);
                        Linea(21, 9, 15, 15);
                        break;
                    case TipoAzione.ParcoConIVicini: // albero e una persona
                        Albero();
                        Cerchio(19, 12, 2f);
                        ArcoAlto(19, 20, 3.5f);
                        break;
                    case TipoAzione.ParcoAPagamento: // albero e una moneta
                        Albero();
                        Cerchio(19, 16, 3.5f);
                        Linea(19, 14, 19, 18);
                        break;
                    case TipoAzione.FareUnFavore: // pacco regalo
                        Chiusa(4, 10, 20, 10, 20, 21, 4, 21);
                        Linea(3, 7, 21, 7, 21, 10, 3, 10, 3, 7);
                        Linea(12, 7, 12, 21);
                        _p.BeginPath();
                        _p.MoveTo(P(12, 7));
                        _p.BezierCurveTo(P(8, 2), P(5, 6), P(12, 7));
                        _p.BezierCurveTo(P(19, 6), P(16, 2), P(12, 7));
                        _p.Stroke();
                        break;
                    // Fermento 1: le azioni degli affari e del lavoro.
                    case TipoAzione.ApriBancarella: // tenda e banco
                        Linea(3, 9, 21, 9, 19, 5, 5, 5, 3, 9);
                        Linea(9, 5, 8, 9);
                        Linea(15, 5, 16, 9);
                        Linea(5, 9, 5, 20);
                        Linea(19, 9, 19, 20);
                        Linea(4, 14, 20, 14);
                        break;
                    case TipoAzione.ApriBottega: // martello
                        Chiusa(5, 4, 15, 4, 15, 9, 5, 9);
                        Linea(10, 9, 10, 21);
                        break;
                    case TipoAzione.ComprareNegozio: // cartellino del prezzo
                        Chiusa(4, 12, 12, 4, 20, 4, 20, 12, 12, 20);
                        Cerchio(16, 8, 1.5f, true);
                        break;
                    case TipoAzione.Assumere: // T48: valigetta con il piu'
                        Chiusa(3, 8, 21, 8, 21, 20, 3, 20);
                        Linea(9, 8, 9, 5, 15, 5, 15, 8);
                        Linea(12, 11, 12, 17);
                        Linea(9, 14, 15, 14);
                        break;
                    case TipoAzione.PrendereCliente: // borsa della spesa
                        Chiusa(5, 9, 19, 9, 18, 21, 6, 21);
                        ArcoAlto(12, 9, 4f);
                        break;
                    case TipoAzione.Licenziare: // T48: porta e freccia che esce
                        Linea(12, 8, 12, 4, 4, 4, 4, 21, 12, 21, 12, 17);
                        Linea(8, 12.5f, 21, 12.5f);
                        Linea(17, 8.5f, 21, 12.5f, 17, 16.5f);
                        break;
                    case TipoAzione.Copertura: // maschera
                        Chiusa(3, 8, 21, 8, 20, 14, 14, 15, 12, 12, 10, 15, 4, 14);
                        Cerchio(8, 11, 1.2f, true);
                        Cerchio(16, 11, 1.2f, true);
                        break;
                    case TipoAzione.ChiedereUnPrestito: // moneta e freccia verso di te
                        Cerchio(9, 12, 6f);
                        Linea(9, 9, 9, 15);
                        Linea(16, 12, 22, 12);
                        Linea(19, 9, 16, 12, 19, 15);
                        break;
                    case TipoAzione.RisolvereSciopero: // pugno chiuso stilizzato: cartello
                        Chiusa(5, 4, 19, 4, 19, 12, 5, 12);
                        Linea(12, 12, 12, 21);
                        break;
                    // Fermento 2: incontri, isolato, uomini, collaboratori.
                    case TipoAzione.FarIncontrare: // due teste unite da una linea
                        Cerchio(6, 9, 3f);
                        Cerchio(18, 9, 3f);
                        Linea(3, 20, 3, 16, 9, 16, 9, 20);
                        Linea(15, 20, 15, 16, 21, 16, 21, 20);
                        Linea(9, 12, 15, 12);
                        break;
                    case TipoAzione.Volantini: // due fogli sovrapposti
                        Chiusa(8, 3, 20, 3, 20, 17, 8, 17);
                        Linea(5, 7, 5, 21, 16, 21);
                        Linea(11, 8, 17, 8);
                        Linea(11, 12, 17, 12);
                        break;
                    case TipoAzione.FestaDiQuartiere: // filo di bandierine
                        Linea(2, 6, 22, 6);
                        Chiusa(4, 6, 8, 6, 6, 11);
                        Chiusa(10, 6, 14, 6, 12, 11);
                        Chiusa(16, 6, 20, 6, 18, 11);
                        Linea(4, 20, 20, 20);
                        Linea(12, 14, 12, 20);
                        break;
                    case TipoAzione.IlluminareERipulire: // lampione
                        Linea(8, 21, 16, 21);
                        Linea(12, 21, 12, 6);
                        Linea(12, 6, 17, 6);
                        Chiusa(15, 6, 19, 6, 20, 10, 14, 10);
                        Linea(17, 12, 17, 14);
                        break;
                    case TipoAzione.NominareCollaboratore:
                    case TipoAzione.OrdineCollaboratore:
                    case TipoAzione.RevocareCollaboratore: // persona con la fascia al braccio
                        Cerchio(12, 6, 3f);
                        Chiusa(7, 11, 17, 11, 17, 21, 7, 21);
                        Linea(4, 14, 7, 14);
                        Linea(4, 17, 7, 17);
                        Linea(4, 14, 4, 17);
                        break;
                    case TipoAzione.Affidare:
                    case TipoAzione.RevocareIncarico: // T61: persona con il fumetto della parola
                        Cerchio(8, 9, 3f);
                        Chiusa(3, 21, 3, 15, 13, 15, 13, 21);
                        Chiusa(13, 3, 22, 3, 22, 9, 17, 9, 15, 12, 15, 9, 13, 9);
                        break;
                    case TipoAzione.PortareViaUnUomo: // T48: persona presa da una freccia curva che la porta via
                        Cerchio(16, 9, 2.6f);
                        ArcoAlto(16, 20, 4.5f);
                        Curva(11, 4, 3, 4, 4, 15);
                        Linea(1.5f, 12, 4, 15, 7, 12.5f);
                        break;
                    case TipoAzione.CorrompereLaPolizia: // busta passata sotto un berretto
                        Chiusa(5, 6, 19, 6, 17, 9, 7, 9);
                        Linea(9, 4, 15, 4, 17, 6);
                        Chiusa(4, 14, 20, 14, 20, 21, 4, 21);
                        Linea(4, 14, 12, 18, 20, 14);
                        break;
                    // T48: le azioni dei menu e della scheda, per la guida.
                    case TipoAzione.AmbulatorioConIVicini:
                    case TipoAzione.AmbulatorioAPagamento: // croce
                        Chiusa(9, 4, 15, 4, 15, 9, 20, 9, 20, 15, 15, 15, 15, 20, 9, 20, 9, 15, 4, 15, 4, 9, 9, 9);
                        break;
                    case TipoAzione.ClinicaConIVicini:
                    case TipoAzione.ClinicaAPagamento: // edificio con la croce
                        Chiusa(3, 8, 12, 3, 21, 8, 21, 21, 3, 21);
                        Linea(12, 10, 12, 18);
                        Linea(8, 14, 16, 14);
                        break;
                    case TipoAzione.ScuolaConIVicini:
                    case TipoAzione.ScuolaAPagamento: // libro aperto
                        Chiusa(12, 6, 4, 4, 4, 18, 12, 20);
                        Chiusa(12, 6, 20, 4, 20, 18, 12, 20);
                        break;
                    case TipoAzione.PostoDiPolizia: // distintivo a stella
                        Chiusa(12, 3, 14.6f, 9.2f, 21.5f, 9.4f, 16.2f, 13.8f, 17.9f, 20.6f, 12, 16.9f, 6.1f, 20.6f, 7.8f, 13.8f, 2.5f, 9.4f, 9.4f, 9.2f);
                        break;
                    case TipoAzione.ChiudereEdificio: // lucchetto chiuso
                        Chiusa(5, 11, 19, 11, 19, 21, 5, 21);
                        ArcoAlto(12, 8, 4.5f);
                        Linea(7.5f, 8, 7.5f, 11);
                        Linea(16.5f, 8, 16.5f, 11);
                        Cerchio(12, 16, 1.3f, true);
                        break;
                    case TipoAzione.RiaprireEdificio: // lucchetto aperto
                        Chiusa(5, 11, 19, 11, 19, 21, 5, 21);
                        ArcoAlto(15.5f, 6, 3.5f);
                        Linea(19, 6, 19, 11);
                        Linea(12, 6, 12, 7.5f);
                        Cerchio(12, 16, 1.3f, true);
                        break;
                    case TipoAzione.Demolire:
                    case TipoAzione.DemolireAttivita: // palla della demolizione
                        Linea(4, 21, 4, 3, 18, 3);
                        Linea(18, 3, 16, 11);
                        Cerchio(15.5f, 15, 4f, true);
                        break;
                    case TipoAzione.CambiareQuota: // due cursori
                        Linea(4, 8, 20, 8);
                        Cerchio(9, 8, 2.5f, true);
                        Linea(4, 16, 20, 16);
                        Cerchio(16, 16, 2.5f, true);
                        break;
                    case TipoAzione.Promettere: // coccarda
                        Cerchio(12, 9, 5);
                        Linea(9.5f, 13.5f, 7, 21, 10, 19);
                        Linea(14.5f, 13.5f, 17, 21, 14, 19);
                        break;
                    case TipoAzione.Ampliare: // casetta e piu'
                        Chiusa(3, 11, 8, 6, 13, 11, 13, 20, 3, 20);
                        Linea(18, 9, 18, 17);
                        Linea(14, 13, 22, 13);
                        break;
                    case TipoAzione.IngrandireAttivita: // tre barre che crescono
                        Chiusa(4, 14, 8, 14, 8, 20, 4, 20);
                        Chiusa(10, 10, 14, 10, 14, 20, 10, 20);
                        Chiusa(16, 5, 20, 5, 20, 20, 16, 20);
                        break;
                    case TipoAzione.VendereAttivita: // cartello appeso
                        Linea(4, 21, 4, 3, 20, 3);
                        Linea(9, 3, 9, 7);
                        Linea(17, 3, 17, 7);
                        Chiusa(7, 7, 19, 7, 19, 15, 7, 15);
                        break;
                    case TipoAzione.CentroSocialeConIVicini:
                    case TipoAzione.CentroSocialeAPagamento: // casa con il cuore
                        Chiusa(4, 11, 12, 4, 20, 11, 20, 21, 4, 21);
                        _p.BeginPath();
                        _p.MoveTo(P(12, 18.5f));
                        _p.BezierCurveTo(P(7, 15), P(8.5f, 10.5f), P(12, 13));
                        _p.BezierCurveTo(P(15.5f, 10.5f), P(17, 15), P(12, 18.5f));
                        _p.Stroke();
                        break;
                    case TipoAzione.CampoSportivoConIVicini:
                    case TipoAzione.CampoSportivoAPagamento: // pallone
                        Cerchio(12, 12, 8.5f);
                        Chiusa(12, 8.5f, 15.3f, 10.9f, 14, 14.8f, 10, 14.8f, 8.7f, 10.9f);
                        break;
                    case TipoAzione.MensaConIVicini:
                    case TipoAzione.MensaAPagamento: // ciotola con il vapore
                        Linea(3, 13, 21, 13);
                        _p.BeginPath();
                        _p.Arc(P(12, 13), 8 * _s, Angle.Degrees(0), Angle.Degrees(180));
                        _p.Stroke();
                        Linea(9, 9, 9, 5);
                        Linea(12, 9, 12, 4);
                        Linea(15, 9, 15, 5);
                        break;
                    case TipoAzione.Covo: // serranda abbassata
                        Chiusa(4, 5, 20, 5, 20, 21, 4, 21);
                        Linea(4, 9, 20, 9);
                        Linea(4, 13, 20, 13);
                        Linea(4, 17, 20, 17);
                        break;
                    case TipoAzione.Riparare: // martello
                        Chiusa(4, 4, 14, 4, 14, 9, 4, 9);
                        Linea(9, 9, 9, 21);
                        Linea(14, 6, 19, 6);
                        break;
                    case TipoAzione.Sabotare: // rivale vivo 2.1: chiave inglese di traverso su un ingranaggio spezzato
                        Cerchio(8, 8, 3.5f);
                        Linea(10.5f, 10.5f, 20, 20);
                        Linea(4, 20, 9, 15, 7, 13, 12, 18);
                        break;
                    case TipoAzione.Rinforzi: // rivale vivo 2.2: tre teste in fila con un piu'
                        Cerchio(6, 11, 2.4f);
                        Cerchio(12, 11, 2.4f);
                        Cerchio(18, 11, 2.4f);
                        Linea(3, 19, 21, 19);
                        Linea(12, 2, 12, 7);
                        Linea(9.5f, 4.5f, 14.5f, 4.5f);
                        break;
                    case TipoAzione.Ascoltare: // rivale vivo 3: un orecchio
                        _p.BeginPath();
                        _p.Arc(P(13, 9), 6 * _s, Angle.Degrees(180), Angle.Degrees(400));
                        _p.Stroke();
                        Curva(17.6f, 12.9f, 14, 15.5f, 12, 20.5f);
                        _p.BeginPath();
                        _p.Arc(P(13, 9), 2.5f * _s, Angle.Degrees(180), Angle.Degrees(360));
                        _p.Stroke();
                        Linea(15.5f, 9, 13, 13);
                        break;
                }
            }
        }
    }

    /// <summary>T48: le icone dei pulsanti della barra in alto (grafici, salva ed esci), al posto delle parole.</summary>
    public sealed class IconaBarra : VisualElement
    {
        public enum Disegno { Grafici, SalvaEdEsci }

        private readonly Disegno _disegno;

        public IconaBarra(Disegno disegno)
        {
            _disegno = disegno;
            AddToClassList("icona-schermo");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            float s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) / 2f, r.y + (r.height - 24f * s) / 2f);
            Painter2D p = contesto.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 2f * s;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            void Linea(params float[] xy)
            {
                p.BeginPath();
                p.MoveTo(P(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(P(xy[i], xy[i + 1]));
                p.Stroke();
            }

            if (_disegno == Disegno.Grafici)
            {
                Linea(3, 3, 3, 21, 21, 21); // assi
                Linea(6, 17, 10, 11, 14, 14, 20, 6); // la linea che sale
                return;
            }

            // Il dischetto: salva ed esci.
            Linea(4, 3, 17, 3, 21, 7, 21, 21, 4, 21, 4, 3);
            Linea(8, 3, 8, 9, 15, 9, 15, 3);
            Linea(7, 21, 7, 14, 18, 14, 18, 21);
        }
    }

    /// <summary>T48: l'orologio piccolo nell'angolo del pulsante di un'azione in attesa.</summary>
    public sealed class IconaAttesa : VisualElement
    {
        public IconaAttesa()
        {
            AddToClassList("icona-attesa");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            Painter2D p = contesto.painter2D;
            float raggio = Mathf.Min(r.width, r.height) / 2f;
            Vector2 c = r.center;
            p.fillColor = new Color32(18, 48, 46, 255);
            p.BeginPath();
            p.Arc(c, raggio, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = Mathf.Max(1.5f, raggio / 4f);
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.Arc(c, raggio * 0.8f, Angle.Degrees(0), Angle.Degrees(360));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(c + new Vector2(0, -raggio * 0.5f));
            p.LineTo(c);
            p.LineTo(c + new Vector2(raggio * 0.4f, 0));
            p.Stroke();
        }
    }

    /// <summary>
    /// T33: l'icona del pulsante tutto schermo, quattro angoli: verso fuori in finestra (allarga), verso dentro a tutto
    /// schermo (torna in finestra). Si ridisegna quando il modo cambia, anche con F11 o Alt+Invio.
    /// </summary>
    public sealed class IconaSchermo : VisualElement
    {
        private readonly System.Func<bool> _tuttoSchermo;
        private bool _disegnato;

        public IconaSchermo(System.Func<bool> tuttoSchermo)
        {
            _tuttoSchermo = tuttoSchermo;
            AddToClassList("icona-schermo");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Disegna;
            schedule.Execute(() => { if (_tuttoSchermo() != _disegnato) MarkDirtyRepaint(); }).Every(150);
        }

        private void Disegna(MeshGenerationContext contesto)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            _disegnato = _tuttoSchermo();
            float s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) / 2f, r.y + (r.height - 24f * s) / 2f);
            Painter2D p = contesto.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 2f * s;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            // Angolo in (x, y) con i due bracci lunghi 6 verso (dx, dy); a tutto schermo l'angolo sta dentro.
            foreach ((float x, float y, float dx, float dy) in new[] { (3f, 3f, 1f, 1f), (21f, 3f, -1f, 1f), (3f, 21f, 1f, -1f), (21f, 21f, -1f, -1f) })
            {
                float cx = _disegnato ? x + dx * 6f : x, cy = _disegnato ? y + dy * 6f : y;
                float bx = _disegnato ? -dx : dx, by = _disegnato ? -dy : dy;
                p.BeginPath();
                p.MoveTo(P(cx + bx * 6f, cy));
                p.LineTo(P(cx, cy));
                p.LineTo(P(cx, cy + by * 6f));
                p.Stroke();
            }
        }
    }
}
