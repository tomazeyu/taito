using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Taito.Gioco
{
    /// <summary>
    /// Il JSON minimo del registro delle partite (T18). In Unity non c'e' Newtonsoft e JsonUtility non legge i record.
    /// Numeri sempre con il punto decimale, qualunque sia la lingua del PC (InvariantCulture).
    /// </summary>
    public static class Json
    {
        public static string Numero(double valore) =>
            double.IsNaN(valore) || double.IsInfinity(valore) ? "null" : valore.ToString("R", CultureInfo.InvariantCulture);

        public static string Numero(int valore) => valore.ToString(CultureInfo.InvariantCulture);

        public static string Testo(string valore)
        {
            if (valore == null) return "null";
            var sb = new StringBuilder(valore.Length + 2);
            sb.Append('"');
            foreach (char c in valore)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }

            return sb.Append('"').ToString();
        }

        /// <summary>
        /// Legge un valore JSON: oggetti come Dictionary&lt;string, object&gt;, liste come List&lt;object&gt;,
        /// numeri come double, poi string, bool e null. Rigoroso: un "11,25" e' un errore.
        /// </summary>
        public static object Leggi(string testo)
        {
            if (testo == null) throw new ArgumentNullException(nameof(testo));
            var lettore = new Lettore(testo);
            object valore = lettore.Valore();
            lettore.Spazi();
            if (!lettore.Finito) throw lettore.Errore("testo in piu' dopo il valore");
            return valore;
        }

        /// <summary>Uguaglianza profonda tra due valori letti con <see cref="Leggi"/>.</summary>
        public static bool Uguali(object a, object b)
        {
            if (a == null || b == null) return a == null && b == null;
            if (a is Dictionary<string, object> da && b is Dictionary<string, object> db)
            {
                if (da.Count != db.Count) return false;
                foreach (var kv in da)
                    if (!db.TryGetValue(kv.Key, out object altro) || !Uguali(kv.Value, altro)) return false;
                return true;
            }

            if (a is List<object> la && b is List<object> lb)
            {
                if (la.Count != lb.Count) return false;
                for (int i = 0; i < la.Count; i++)
                    if (!Uguali(la[i], lb[i])) return false;
                return true;
            }

            return a.Equals(b);
        }

        private sealed class Lettore
        {
            private readonly string _t;
            private int _i;

            public Lettore(string testo) => _t = testo;

            public bool Finito => _i >= _t.Length;

            public FormatException Errore(string cosa) => new FormatException($"JSON non valido al carattere {_i}: {cosa}.");

            public void Spazi()
            {
                while (_i < _t.Length && (_t[_i] == ' ' || _t[_i] == '\t' || _t[_i] == '\n' || _t[_i] == '\r')) _i++;
            }

            private char Prossimo()
            {
                Spazi();
                if (Finito) throw Errore("fine inattesa");
                return _t[_i];
            }

            private void Aspetta(char c)
            {
                if (Prossimo() != c) throw Errore($"atteso '{c}'");
                _i++;
            }

            public object Valore()
            {
                char c = Prossimo();
                switch (c)
                {
                    case '{': return Oggetto();
                    case '[': return Lista();
                    case '"': return Stringa();
                    case 't': Parola("true"); return true;
                    case 'f': Parola("false"); return false;
                    case 'n': Parola("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return NumeroLetto();
                        throw Errore($"carattere inatteso '{c}'");
                }
            }

            private void Parola(string parola)
            {
                if (string.CompareOrdinal(_t, _i, parola, 0, parola.Length) != 0) throw Errore($"atteso {parola}");
                _i += parola.Length;
            }

            private Dictionary<string, object> Oggetto()
            {
                var oggetto = new Dictionary<string, object>();
                Aspetta('{');
                if (Prossimo() == '}') { _i++; return oggetto; }
                while (true)
                {
                    if (Prossimo() != '"') throw Errore("attesa una chiave tra virgolette");
                    string chiave = Stringa();
                    if (oggetto.ContainsKey(chiave)) throw Errore($"chiave ripetuta '{chiave}'");
                    Aspetta(':');
                    oggetto[chiave] = Valore();
                    char c = Prossimo();
                    _i++;
                    if (c == '}') return oggetto;
                    if (c != ',') throw Errore("attesa ',' o '}'");
                }
            }

            private List<object> Lista()
            {
                var lista = new List<object>();
                Aspetta('[');
                if (Prossimo() == ']') { _i++; return lista; }
                while (true)
                {
                    lista.Add(Valore());
                    char c = Prossimo();
                    _i++;
                    if (c == ']') return lista;
                    if (c != ',') throw Errore("attesa ',' o ']'");
                }
            }

            private string Stringa()
            {
                Aspetta('"');
                var sb = new StringBuilder();
                while (true)
                {
                    if (Finito) throw Errore("stringa non chiusa");
                    char c = _t[_i++];
                    if (c == '"') return sb.ToString();
                    if (c < ' ') throw Errore("carattere di controllo in una stringa");
                    if (c != '\\') { sb.Append(c); continue; }
                    if (Finito) throw Errore("stringa non chiusa");
                    char e = _t[_i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (_i + 4 > _t.Length) throw Errore("\\u incompleto");
                            sb.Append((char)int.Parse(_t.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            _i += 4;
                            break;
                        default: throw Errore($"escape sconosciuto '\\{e}'");
                    }
                }
            }

            private double NumeroLetto()
            {
                int inizio = _i;
                if (_t[_i] == '-') _i++;
                if (Finito || !char.IsDigit(_t[_i])) throw Errore("numero senza cifre");
                if (_t[_i] == '0') _i++;
                else Cifre();
                if (!Finito && _t[_i] == '.')
                {
                    _i++;
                    if (Finito || !char.IsDigit(_t[_i])) throw Errore("cifre attese dopo il punto");
                    Cifre();
                }

                if (!Finito && (_t[_i] == 'e' || _t[_i] == 'E'))
                {
                    _i++;
                    if (!Finito && (_t[_i] == '+' || _t[_i] == '-')) _i++;
                    if (Finito || !char.IsDigit(_t[_i])) throw Errore("esponente senza cifre");
                    Cifre();
                }

                return double.Parse(_t.Substring(inizio, _i - inizio), NumberStyles.Float, CultureInfo.InvariantCulture);
            }

            private void Cifre()
            {
                while (!Finito && _t[_i] >= '0' && _t[_i] <= '9') _i++;
            }
        }
    }

    /// <summary>Un oggetto JSON scritto campo per campo, nell'ordine dato.</summary>
    public sealed class OggettoJson
    {
        private readonly StringBuilder _sb = new StringBuilder("{");
        private bool _primo = true;

        private OggettoJson Chiave(string chiave)
        {
            if (!_primo) _sb.Append(',');
            _primo = false;
            _sb.Append(Json.Testo(chiave)).Append(':');
            return this;
        }

        public OggettoJson Campo(string chiave, int valore) { Chiave(chiave)._sb.Append(Json.Numero(valore)); return this; }

        public OggettoJson Campo(string chiave, int? valore) =>
            valore.HasValue ? Campo(chiave, valore.Value) : Grezzo(chiave, "null");

        public OggettoJson Campo(string chiave, double valore) { Chiave(chiave)._sb.Append(Json.Numero(valore)); return this; }

        public OggettoJson Campo(string chiave, bool valore) { Chiave(chiave)._sb.Append(valore ? "true" : "false"); return this; }

        public OggettoJson Campo(string chiave, string valore) { Chiave(chiave)._sb.Append(Json.Testo(valore)); return this; }

        public OggettoJson Campo(string chiave, OggettoJson valore) => Grezzo(chiave, valore?.ToString() ?? "null");

        public OggettoJson Campo(string chiave, ListaJson valore) => Grezzo(chiave, valore?.ToString() ?? "null");

        /// <summary>Un valore gia' scritto in JSON.</summary>
        public OggettoJson Grezzo(string chiave, string json) { Chiave(chiave)._sb.Append(json); return this; }

        public override string ToString() => _sb.ToString() + "}";
    }

    /// <summary>Una lista JSON scritta elemento per elemento.</summary>
    public sealed class ListaJson
    {
        private readonly StringBuilder _sb = new StringBuilder("[");
        private bool _primo = true;

        private ListaJson Grezzo(string json)
        {
            if (!_primo) _sb.Append(',');
            _primo = false;
            _sb.Append(json);
            return this;
        }

        public ListaJson Aggiungi(int valore) => Grezzo(Json.Numero(valore));

        public ListaJson Aggiungi(string valore) => Grezzo(Json.Testo(valore));

        public ListaJson Aggiungi(OggettoJson valore) => Grezzo(valore.ToString());

        /// <summary>T66: una lista dentro la lista (i gruppi ricordati).</summary>
        public ListaJson Aggiungi(ListaJson valore) => Grezzo(valore.ToString());

        public override string ToString() => _sb.ToString() + "]";
    }
}
