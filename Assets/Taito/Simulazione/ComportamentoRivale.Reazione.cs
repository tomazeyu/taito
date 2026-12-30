using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// T73, il rivale che reagisce [inventata per il gioco]: la reazione ai tuoi 5 isolati lascia tempo al resto
    /// (V238), comincia dal suo isolato in pericolo e dai cantieri (V239), colpisce il tuo isolato dove gli manca meno gente (V240) e lo
    /// lascia se non convince nessuno (V241). Il resto del turno resta quello di sempre: difesa, cantieri, piano, crediti.
    /// Un interruttore per rivale; spento, la reazione e' quella di V139.
    /// </summary>
    internal sealed partial class ComportamentoRivale
    {
        /// <summary>V241: da quale settimana colpisce questo isolato e quanta gente li' non stava con te.</summary>
        private int _colpisceDa, _nonConTeAllora;

        /// <summary>V239: il suo isolato in pericolo che difende adesso.</summary>
        private int? _difende;

        private bool Misurata => _p.Rivale == TipoRivale.BandaDelMercato ? Par.ReazioneMisurataBanda
            : _p.Rivale == TipoRivale.Imprenditore ? Par.ReazioneMisurataImprenditore
            : Par.ReazioneMisurataAttivista;

        /// <summary>Al posto di <see cref="AggiornaLaReazione"/>: sceglie dove difendersi e dove colpire, e lo dice.</summary>
        private void AggiornaLaReazioneMisurata()
        {
            int tuoi = _p.IsolatiTenuti(Tu);
            int? prima = _forte ?? _annuncioForte;
            bool annuncia = tuoi >= Par.IsolatiPerAnnuncio && tuoi < Par.IsolatiPerVittoria && !_p.InTregua;
            bool colpisce = tuoi >= Par.IsolatiPerVittoria;
            _forte = null;
            _annuncioForte = null;

            int? lasciato = null;
            if (annuncia || colpisce)
            {
                int? bersaglio = prima;
                if (bersaglio.HasValue && !SiPuoColpire(_p.Quartiere.Isolati[bersaglio.Value])) bersaglio = null;
                if (bersaglio.HasValue && colpisce && _p.IsolatoDellaReazione == bersaglio
                    && _settimana - _colpisceDa >= Par.SettimaneControlloPiano)
                {
                    int ora = NonConTe(_p.Quartiere.Isolati[bersaglio.Value]);
                    if (ora <= _nonConTeAllora)
                    {
                        _lasciati[bersaglio.Value] = _settimana + Par.SettimaneIsolatoLasciato - 1;
                        lasciato = bersaglio;
                        bersaglio = null;
                    }
                    else
                    {
                        _colpisceDa = _settimana;
                        _nonConTeAllora = ora;
                    }
                }

                bersaglio ??= DoveGliMancaMeno()?.Id;
                if (bersaglio.HasValue && (bersaglio != prima || colpisce && _p.IsolatoDellaReazione != bersaglio))
                {
                    _colpisceDa = _settimana;
                    _nonConTeAllora = NonConTe(_p.Quartiere.Isolati[bersaglio.Value]);
                }

                if (colpisce) _forte = bersaglio;
                else _annuncioForte = bersaglio;
                if (bersaglio.HasValue && bersaglio != prima) _p.Annuncia(new Voce(Lui, bersaglio.Value, _settimana, _settimana + 1));
            }

            _difende = colpisce ? InPericolo()?.Id : null;
            _p.SegnaLaReazioneMisurata(_annuncioForte, _forte, _difende, lasciato);
        }

        private bool SiPuoColpire(Isolato isolato) =>
            isolato.TenutoDa == Tu && !Lasciato(isolato.Id) && !isolato.ChiusoA(Lui, _settimana) && !_p.VietatoAlRivale(isolato.Id);

        private int NonConTe(Isolato isolato)
        {
            int n = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (!_p.PosizioneDi(abitante).StaCon(Tu)) n++;
            return n;
        }

        /// <summary>
        /// V240: il tuo isolato con il costo piu' basso: la gente che gli manca (con le frazioni), pesata come nel piano, piu' le
        /// tue difese. Prima quelli che confinano con lui; a parita' l'id piu' basso.
        /// </summary>
        private Isolato DoveGliMancaMeno()
        {
            Isolato scelto = null;
            double minimo = double.MaxValue;
            double pesoDifesa = PesiDelTemperamento.Difesa;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (!SiPuoColpire(isolato)) continue;
                double costo = MancanoConLeFrazioni(new Candidato(isolato, TipoPiano.Togliere, MancanoPerPrenderlo(isolato), 0)) * Difficolta(isolato)
                               + pesoDifesa * DifesaTua(isolato) + (ConfinaConUnoMio(isolato.Id) ? 0 : 1000);
                // A pari gente, chi ti sostiene meno rispetto a lui: meno di una persona in tutto.
                double divario = 0;
                foreach (Abitante abitante in isolato.Abitanti) divario += abitante.Sostegno(Tu) - abitante.Sostegno(Lui);
                costo += (100 + divario / isolato.Abitanti.Count) / 201;
                if (costo >= minimo) continue;
                minimo = costo;
                scelto = isolato;
            }

            return scelto;
        }

        /// <summary>
        /// V239: il suo isolato in bilico dove ci sei anche tu (alla banda basta che confini con uno tuo) con meno margine; a
        /// parita' l'id piu' basso.
        /// </summary>
        private Isolato InPericolo()
        {
            Isolato scelto = null;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.TenutoDa != Lui || !CiSei(isolato) && !(_p.Rivale == TipoRivale.BandaDelMercato && ConfinaConUnoTuo(isolato.Id)) || Margine(isolato) > Par.MargineInBilico) continue;
                if (scelto == null || Margine(isolato) < Margine(scelto)) scelto = isolato;
            }

            return scelto;
        }

        private bool ConfinaConUnoTuo(int isolato)
        {
            foreach (Isolato tuo in _p.Quartiere.Isolati)
                if (tuo.TenutoDa == Tu && Rete.Confinanti(tuo.Id, isolato)) return true;
            return false;
        }

        /// <summary>V238: il tempo sotto cui la reazione si ferma.</summary>
        private int TempoDaLasciare() => Io.Tempo - (int)Math.Floor(Io.Tempo * Par.QuotaTempoReazione);

        /// <summary>
        /// L'attivista: prima il suo isolato in pericolo (festa o volantini, parole, un cantiere), poi i cantieri dove servono,
        /// poi il tempo che resta sul tuo isolato. Con un tetto al tempo chiedeva ai militanti ogni settimana e nessuno vinceva piu'.
        /// </summary>
        private void ReazioneMisurataAttivista()
        {
            if (_difende.HasValue)
            {
                Isolato suo = _p.Quartiere.Isolati[_difende.Value];
                if (!Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, suo.Id))) Prova(new Azione(Lui, TipoAzione.Volantini, suo.Id));
                ParlaNellIsolato(suo, Par.ParlatePerAllargarsi);
                CostruisceQui(suo);
            }

            if (_p.IsolatiTenuti(Tu) < Par.IsolatiPerVittoria) return;
            FaIlParco();
            Costruisce();
            if (!_forte.HasValue) return;
            Isolato verso = _p.Quartiere.Isolati[_forte.Value];
            Prova(Azione.Assemblea(Lui, verso.Id));
            if (!Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, verso.Id))) Prova(new Azione(Lui, TipoAzione.Volantini, verso.Id));
            ParlaFinoA(verso, 0);
        }

        /// <summary>Parla a chi non lo segue, dal piu' vicino a lui, finche' non resta il tempo da lasciare.</summary>
        private void ParlaFinoA(Isolato verso, int lascia)
        {
            var daConvincere = new List<Abitante>();
            foreach (Abitante abitante in verso.Abitanti)
                if (!_p.PosizioneDi(abitante).Segue(Lui)) daConvincere.Add(abitante);
            daConvincere.Sort((a, b) =>
            {
                double va = a.Sostegno(Lui) - a.Sostegno(Tu), vb = b.Sostegno(Lui) - b.Sostegno(Tu);
                return va != vb ? vb.CompareTo(va) : a.Id.CompareTo(b.Id);
            });
            bool aiutato = false;
            foreach (Abitante abitante in PrimaChiNonHaSentito(_p, daConvincere))
            {
                if (Io.Tempo - Par.TempoAzione < lascia) break;
                // L'imprenditore, con i crediti che avanzano: un aiuto a settimana. All'attivista no: allungava le partite.
                if (_p.Rivale == TipoRivale.Imprenditore && !aiutato && _p.CreditiLiberi(Lui) >= Par.CostoAiuto && Prova(Azione.Aiutare(Lui, abitante.Id))) { aiutato = true; continue; }
                Prova(Azione.Parlare(Lui, abitante.Id));
            }
        }

        /// <summary>V239: un cantiere con i vicini nell'isolato in pericolo: scuola, centro sociale o mensa, il primo che puo'.</summary>
        private void CostruisceQui(Isolato suo)
        {
            if (!Par.Costruire || CantiereAperto()) return;
            var qui = new List<Isolato> { suo };
            if (ProvaACostruire(TipoAzione.ScuolaConIVicini, qui)) return;
            if (!Par.RivaleUsaLeNovita || ProvaACostruire(TipoAzione.CentroSocialeConIVicini, qui)) return;
            ProvaACostruire(TipoAzione.MensaConIVicini, qui);
        }

        /// <summary>L'imprenditore: assume e parla nel suo in pericolo; nel tuo compra, apre, assume, strappa, festa e parole.</summary>
        private void ReazioneMisurataImprenditore()
        {
            int lascia = TempoDaLasciare();
            if (_difende.HasValue)
            {
                Isolato suo = _p.Quartiere.Isolati[_difende.Value];
                Assume(suo);
                ApreLi(suo);
                Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, suo.Id));
                ParlaNellIsolato(suo, Par.ParlatePerAllargarsi);
            }

            if (!_forte.HasValue) return;
            Isolato verso = _p.Quartiere.Isolati[_forte.Value];
            if (Io.Tempo > lascia) CompraNegozi(verso);
            if (Io.Tempo > lascia) ApreLi(verso);
            if (Io.Tempo > lascia) Assume(verso);
            if (Io.Tempo > lascia) StrappaDipendenti(verso);
            if (Io.Tempo - Par.TempoFesta >= lascia) Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, verso.Id));
            ParlaFinoA(verso, lascia);
        }

        /// <summary>
        /// La banda: recluta come prima; con un suo isolato in pericolo ci richiama gli uomini (uno resta dove tiene) e non
        /// colpisce; altrimenti li porta sul tuo. Punisce e intimidisce solo se il sospetto dopo resta sotto la soglia per
        /// nascondersi, e lascia un po' di tempo ai favori e al resto.
        /// </summary>
        private void ReazioneMisurataBanda(List<int> calmi)
        {
            if (_p.IsolatiTenuti(Tu) < Par.IsolatiPerVittoria) return; // sotto i 5 isolati recluta come sempre
            int lascia = TempoDaLasciare();
            while (!_p.OltreIlLimite(Lui, 1) && Io.Denaro - Par.CostoUomo >= (_p.UominiTotali(Lui) + 1) * Par.StipendioUomo
                   && Io.Tempo - Par.TempoAzione >= lascia && Prova(Azione.Reclutare(Lui))) { }

            if (_difende.HasValue)
            {
                Isolato suo = _p.Quartiere.Isolati[_difende.Value];
                if (!suo.RitiratoDa(Lui, _settimana))
                {
                    RaccogliGliSparsi(suo);
                    Ammassa(suo, 0);
                }

                return;
            }

            if (!_forte.HasValue) return;
            Isolato verso = _p.Quartiere.Isolati[_forte.Value];
            RaccogliGliSparsi(verso);
            Ammassa(verso, 0);
            if (Io.Sospetto + Par.SospettoPunizione < Par.SogliaNascondersi && Io.Tempo - Par.TempoPunizione >= lascia
                && PuoColpire(verso.Id, calmi) && ChiTiSegueDiPiu(verso) is Abitante bersaglio)
                Punisce(bersaglio);
            int quante = 0;
            double sospetto = Io.Sospetto;
            for (int tempo = Io.Tempo; tempo - Par.TempoAzione >= lascia
                                       && sospetto + Par.SospettoIntimidazione < Par.SogliaNascondersi; tempo -= Par.TempoAzione)
            {
                quante++;
                sospetto += Par.SospettoIntimidazione;
            }

            Ammassa(verso, quante);
        }
    }
}