using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Un rivale vivo, parte 2: come il rivale usa le mosse nuove, con PuoFare/Esegui e gli stessi costi tuoi.
    /// La banda sabota e chiama i rinforzi; tutti e due risolvono gli scioperi delle loro attivita'. Tutto [inventata per il gioco].
    /// </summary>
    internal sealed partial class ComportamentoRivale
    {
        /// <summary>
        /// 2.1: la banda, se non e' nascosta, sabota una tua struttura dove ha almeno 2 uomini e non sei difeso, se il
        /// sospetto dopo (+15, o +30 con la polizia pulita vicino) resta sotto 80 (poi si nasconde comprando il silenzio, come
        /// sempre). Prima nell'isolato del piano, poi l'attivita' di livello piu' alto, poi gli edifici; a parita' l'id piu' basso.
        /// </summary>
        private void Sabota()
        {
            if (!Par.Sabotare || Nascosta) return;
            if (_settimana < _p.ProssimoSabotaggio(Lui) || Io.Tempo < Par.TempoSabotare) return;
            int? piano = _p.PianoDelRivale?.Isolato;
            Azione migliore = null;
            int punteggioMigliore = int.MinValue;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.Uomini(Lui) < Par.UominiSabotare) continue;
                double aumento = _p.PoliziaPulitaVicino(isolato, Lui) ? Par.SospettoSabotareConPolizia : Par.SospettoSabotare;
                if (Io.Sospetto + aumento >= Par.SospettoMassimoSabotaggioRivale) continue;
                int bonus = isolato.Id == piano ? 100 : 0;
                foreach (Attivita a in isolato.Attivita)
                {
                    if (a.Di != Tu) continue;
                    Azione azione = Azione.SabotaAttivita(Lui, isolato.Id, a.Id);
                    Valuta(azione, bonus + 10 * a.Livello);
                }

                foreach (Edificio e in isolato.Edifici)
                {
                    if (e.Di != Tu) continue;
                    Valuta(Azione.SabotaEdificio(Lui, isolato.Id, e.Base), bonus + 5);
                }
            }

            if (migliore != null) Prova(migliore);

            void Valuta(Azione azione, int punteggio)
            {
                if (punteggio <= punteggioMigliore || _p.PuoFare(azione) != MotivoRifiuto.Nessuno) return;
                migliore = azione;
                punteggioMigliore = punteggio;
            }
        }

        /// <summary>
        /// 2.2: la banda chiama i rinforzi quando ha un piano per prendere o togliere un isolato, non puo' reclutare per il
        /// limite e i crediti liberi coprono il costo e gli stipendi dei tre uomini per tutte le settimane.
        /// </summary>
        private void ChiamaIRinforzi()
        {
            PianoRivale piano = _p.PianoDelRivale;
            if (!Par.Rinforzi || piano == null || piano.Tipo == TipoPiano.Difendere || !_p.OltreIlLimite(Lui, 1)) return;
            if (Io.Sospetto + Par.SospettoRinforzi >= Par.SogliaNascondersi) return;
            int servono = Par.CostoRinforzi + Par.UominiRinforzi * Par.StipendioUomo * Par.SettimaneRinforzi;
            if (_p.CreditiLiberi(Lui) >= servono) Prova(Azione.Rinforzi(Lui));
        }

        /// <summary>
        /// 2.4: risolve gli scioperi delle sue attivita'. La banda manda un uomo se ne ha uno libero; altrimenti, e per
        /// l'attivista, paga se i crediti liberi bastano, se no ascolta (una settimana chiusa).
        /// </summary>
        private void RisolveGliScioperi()
        {
            if (!Par.SindacatoPerTutti || !Par.Scioperi) return;
            foreach (Attivita a in new List<Attivita>(_p.TutteLeAttivita()))
            {
                if (a.Di != Lui || !a.InSciopero) continue;
                if (_p.Rivale == TipoRivale.BandaDelMercato && Prova(Azione.Sciopero(Lui, a.Isolato, a.Id, 2))) continue;
                Azione paga = Azione.Sciopero(Lui, a.Isolato, a.Id, 0);
                if (_p.CreditiLiberi(Lui) >= _p.CostoDi(paga).Denaro && Prova(paga)) continue;
                Prova(Azione.Sciopero(Lui, a.Isolato, a.Id, 1));
            }
        }
    }
}
