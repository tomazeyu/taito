using System.Collections.Generic;

namespace Taito.Simulazione
{
    // Un rivale vivo, parte 6: l'attivista rivale e l'imprenditore fanno l'opera del quartiere, se possono.
    // La banda usa i crediti in uomini, rinforzi e corruzione. [inventata per il gioco]
    internal sealed partial class ComportamentoRivale
    {
        /// <summary>
        /// 6: nel suo isolato con piu' isolati suoi accanto (a parita' l'id piu' basso), l'opera che alza la cosa piu' bassa
        /// li': ambiente (piazza), salute (poliambulatorio) o ricchezza (mercato coperto). Solo con i crediti liberi.
        /// </summary>
        private void CostruisceLOpera()
        {
            if (!Par.OperaDelQuartiere || Io.OperaFatta || _p.SettimanaInCorso < _p.SettimanaDellOpera) return;
            int riserva = _p.Rivale == TipoRivale.Imprenditore ? Par.CreditiRiservaImprenditore : 0;
            if (_p.CreditiLiberi(Lui) < Par.CostoOpera + riserva) return;

            var suoi = new List<Isolato>();
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui) suoi.Add(isolato);
            int Accanto(Isolato i)
            {
                int n = 0;
                foreach (Isolato altro in suoi)
                    if (Rete.Confinanti(i.Id, altro.Id)) n++;
                return n;
            }

            suoi.Sort((a, b) => Accanto(a) != Accanto(b) ? Accanto(b).CompareTo(Accanto(a)) : a.Id.CompareTo(b.Id));
            foreach (Isolato isolato in suoi)
                if (Prova(new Azione(Lui, OperaPerIsolato(isolato), isolato.Id))) return;
        }

        private static TipoAzione OperaPerIsolato(Isolato i)
        {
            if (i.Ambiente <= i.Salute && i.Ambiente <= i.Ricchezza) return TipoAzione.OperaPiazza;
            return i.Salute <= i.Ricchezza ? TipoAzione.OperaPoliambulatorio : TipoAzione.OperaMercatoCoperto;
        }
    }
}
