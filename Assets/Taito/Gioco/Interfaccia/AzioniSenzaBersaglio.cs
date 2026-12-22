using System;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Le azioni che non hanno bersaglio sulla mappa: B1 Reclutare, B6 Comprare il silenzio.</summary>
    public sealed class AzioniSenzaBersaglio
    {
        private readonly VisualElement _contenuto;

        public AzioniSenzaBersaglio(VisualElement colonna)
        {
            colonna.Add(Testo("AZIONI SENZA BERSAGLIO", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Partita p, Action<Azione> fai)
        {
            _contenuto.Clear();
            Azioni(_contenuto, ElencoAzioni.Libere(p), p, fai);
        }
    }
}
