using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Un rivale vivo, parte 5: le mosse dell'imprenditore, in ordine. Mette in salvo i conti; risolve scioperi e ripara;
    /// difende l'isolato in bilico; ti denuncia come l'attivista; assume dove ha posti; ingrandisce; nell'isolato del piano
    /// compra negozi indipendenti, apre un'attivita' e strappa i tuoi dipendenti; poi parla, aiuta e fa una festa pagata.
    /// Come gli altri: solo PuoFare ed Esegui, solo lo stato pubblico, a parita' l'id piu' basso. [inventata per il gioco]
    /// </summary>
    internal sealed partial class ComportamentoRivale
    {
        private void Imprenditore()
        {
            if (Arrestato)
            {
                _perche = PercheMossa.Crescita;
                Assume(null); // arrestato, le sue attivita' vanno avanti da sole (come Cresce per l'attivista)
                _perche = null;
                return;
            }

            _perche = PercheMossa.Conti; // rivale vivo 7: il motivo di ogni passo
            MetteInSalvoIConti();
            RisolveGliScioperi();
            Ripara();
            _perche = PercheMossa.Reazione;
            bool forte = ReazioneForteImprenditore();
            _perche = PercheMossa.Difesa;
            SiDifende();
            DifendeInBilico();
            TiDenuncia();
            _perche = PercheMossa.Crescita;
            Assume(null);
            Ingrandisce();
            _perche = PercheMossa.Piano;
            if (!forte && DoveSiAllarga() is Isolato verso)
            {
                CompraNegozi(verso);
                ApreLi(verso);
                Assume(verso);
                StrappaDipendenti(verso);
                AffidaUnIsolato(verso); // T61
                ParlaNellIsolato(verso, Par.ParlatePerAllargarsi);
            }
            else if (!forte && IlPiuDebole() is Isolato suo)
            {
                ParlaNellIsolato(suo, Par.ParlatePerAllargarsi); // aspettando il piano, si fa conoscere dove e' piu' debole
            }

            _perche = PercheMossa.Crediti;
            UsaICrediti(); // la festa pagata e l'aiuto, come l'attivista (1c)
            _perche = null;
        }

        /// <summary>L'isolato dove si allarga: quello del piano, dalla settimana dopo la voce; senza piano, il bersaglio di V49.</summary>
        private Isolato DoveSiAllarga()
        {
            if (!Par.PianoDelRivale) return Bersaglio(coesioneAlta: true);
            AggiornaIlPiano();
            PianoRivale piano = _p.PianoDelRivale;
            return piano != null && _settimana >= piano.DallaSettimana ? _p.Quartiere.Isolati[piano.Isolato] : null;
        }

        /// <summary>
        /// Conti in rosso (non ha pagato, o i crediti non coprono le spese di qualche settimana): il prestito della banca se
        /// puo'; se gia' non paga da 2 settimane, vende l'attivita' piu' piccola senza dipendenti (a parita', l'id piu' alto).
        /// </summary>
        private void MetteInSalvoIConti()
        {
            if (Io.SettimaneSenzaPagare == 0 && _p.CreditiLiberi(Lui) >= 0) return;
            if (Io.Prestito == null) Prova(Azione.Prestito(Lui, TipoPrestito.Banca));
            if (Io.SettimaneSenzaPagare < 2) return;
            Attivita daVendere = null;
            foreach (Attivita a in _p.TutteLeAttivita())
                if (a.Di == Lui && a.Dipendenti.Count == 0
                    && (daVendere == null || a.Livello < daVendere.Livello || a.Livello == daVendere.Livello && a.Id > daVendere.Id))
                    daVendere = a;
            if (daVendere != null) Prova(Azione.Vendi(Lui, daVendere.Isolato, daVendere.Id));
        }

        /// <summary>Il suo isolato con meno gente dalla sua parte, se gliene manca al massimo una per tenerlo: parla li'.</summary>
        private void DifendeInBilico()
        {
            Isolato debole = IlPiuDebole();
            if (debole == null || Margine(debole) > 1) return;
            Assume(debole);
            ParlaNellIsolato(debole, Par.ParlatePerAllargarsi);
        }

        /// <summary>Il suo isolato con meno gente dalla sua parte (a parita', l'id piu' basso); null se non ne tiene.</summary>
        private Isolato IlPiuDebole()
        {
            Isolato debole = null;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && (debole == null || ConLui(isolato) < ConLui(debole))) debole = isolato;
            return debole;
        }

        /// <summary>Assume chi abita accanto alle sue attivita' pronte (prima chi lo sostiene di piu' rispetto a te).</summary>
        private void Assume(Isolato soloQui)
        {
            foreach (Attivita a in new List<Attivita>(_p.TutteLeAttivita()))
            {
                if (a.Di != Lui || !a.Pronta(_settimana) || soloQui != null && a.Isolato != soloQui.Id) continue;
                var gente = new List<Abitante>(_p.Quartiere.Isolati[a.Isolato].Abitanti);
                gente.Sort((x, y) =>
                {
                    double vx = x.Sostegno(Lui) - x.Sostegno(Tu), vy = y.Sostegno(Lui) - y.Sostegno(Tu);
                    return vx != vy ? vy.CompareTo(vx) : x.Id.CompareTo(y.Id);
                });
                foreach (Abitante chi in gente)
                {
                    if (Io.Tempo < Par.TempoAzione) return;
                    if (chi.Impiego != Impiego.Nessuno) continue; // i tuoi dipendenti solo con StrappaDipendenti
                    if (_p.PuoFare(Azione.Assumi(Lui, chi.Id, a.Id)) == MotivoRifiuto.NessunPosto) break;
                    Prova(Azione.Assumi(Lui, chi.Id, a.Id));
                }
            }
        }

        /// <summary>Ingrandisce le sue attivita' (dal livello piu' alto) se dopo gli restano i crediti di riserva.</summary>
        private void Ingrandisce()
        {
            var sue = new List<Attivita>();
            foreach (Attivita a in _p.TutteLeAttivita())
                if (a.Di == Lui) sue.Add(a);
            sue.Sort((x, y) => x.Livello != y.Livello ? y.Livello.CompareTo(x.Livello) : x.Id.CompareTo(y.Id));
            foreach (Attivita a in sue) ConLaRiserva(Azione.Ingrandisci(Lui, a.Isolato, a.Id));
        }

        /// <summary>I negozi indipendenti pronti nell'isolato dove si allarga.</summary>
        private void CompraNegozi(Isolato verso)
        {
            foreach (Attivita a in new List<Attivita>(verso.Attivita))
                if (a.Indipendente) ConLaRiserva(Azione.ComprareNegozio(Lui, verso.Id, a.Id));
        }

        /// <summary>Un'attivita' nell'isolato dove si allarga, se non ne ha: la bancarella, o la bottega.</summary>
        private void ApreLi(Isolato verso)
        {
            foreach (Attivita a in verso.Attivita)
                if (a.Di == Lui) return;
            if (!ConLaRiserva(Azione.ApriBancarella(Lui, verso.Id))) ConLaRiserva(Azione.ApriBottega(Lui, verso.Id));
        }

        /// <summary>Rivale vivo 2.3: i tuoi dipendenti dove ha un'attivita' con posti (chi ti e' meno fedele prima).</summary>
        private void StrappaDipendenti(Isolato verso)
        {
            if (!Par.StrappareDipendenti) return;
            foreach (Attivita a in new List<Attivita>(verso.Attivita))
            {
                if (a.Di != Lui) continue;
                var tuoi = new List<Abitante>();
                foreach (Abitante chi in verso.Abitanti)
                    if (chi.Impiego == Impiego.Dipendente && chi.ImpiegoDi == Tu) tuoi.Add(chi);
                tuoi.Sort((x, y) => x.Sostegno(Tu) != y.Sostegno(Tu) ? x.Sostegno(Tu).CompareTo(y.Sostegno(Tu)) : x.Id.CompareTo(y.Id));
                foreach (Abitante chi in tuoi) ConLaRiserva(Azione.Assumi(Lui, chi.Id, a.Id));
            }
        }

        /// <summary>Parla agli indecisi (prima i piu' socievoli), poi ai divisi e a chi lavora per lui senza seguirlo.</summary>
        private void ParlaNellIsolato(Isolato isolato, int quante)
        {
            List<Abitante> daConvincere = Indecisi(isolato);
            daConvincere.Sort((a, b) => a.Socievolezza != b.Socievolezza ? b.Socievolezza.CompareTo(a.Socievolezza) : a.Id.CompareTo(b.Id));
            daConvincere.AddRange(Divisi(isolato));
            foreach (Abitante a in isolato.Abitanti)
                if (a.Impiego != Impiego.Nessuno && a.ImpiegoDi == Lui && !_p.PosizioneDi(a).Segue(Lui) && !daConvincere.Contains(a))
                    daConvincere.Add(a);
            int fatte = 0;
            foreach (Abitante abitante in PrimaChiNonHaSentito(_p, daConvincere))
            {
                if (fatte == quante || Io.Tempo < Par.TempoAzione) break;
                if (Prova(Azione.Parlare(Lui, abitante.Id))) fatte++;
            }
        }

        /// <summary>Fermento 5b, da 5 tuoi isolati: nell'isolato annunciato assunzioni, negozi, festa pagata, poi parla.</summary>
        private bool ReazioneForteImprenditore()
        {
            if (Misurata) // T73: poi segue anche il suo piano
            {
                ReazioneMisurataImprenditore();
                return false;
            }

            if (!_forte.HasValue) return false;
            Isolato debole = _p.Quartiere.Isolati[_forte.Value];
            Assume(debole);
            CompraNegozi(debole);
            StrappaDipendenti(debole);
            Prova(new Azione(Lui, TipoAzione.FestaDiQuartiere, debole.Id));
            ParlaNellIsolato(debole, int.MaxValue);
            return true;
        }

        /// <summary>Solo se dopo la spesa gli restano i crediti liberi di riserva.</summary>
        private bool ConLaRiserva(Azione azione) =>
            _p.CreditiLiberi(Lui) - _p.CostoDi(azione).Denaro >= Par.CreditiRiservaImprenditore && Prova(azione);
    }
}
