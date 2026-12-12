using System.Globalization;
using HizliPanel.Models;

namespace HizliPanel.Search.Providers;

/// <summary>Güvenli ifade ayrıştırıcı (recursive descent). Girdi hiçbir zaman kod olarak çalıştırılmaz.</summary>
public static class Calculator
{
    public static bool LooksLikeMath(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        bool op = false, digit = false;
        foreach (var c in s)
        {
            if (char.IsDigit(c)) { digit = true; continue; }
            if (c is ' ' or '.' or ',' or '(' or ')') continue;
            if ("+-*/^x×÷".IndexOf(c) >= 0) { op = true; continue; }
            return false;
        }
        return op && digit;
    }

    public static bool TryEval(string expr, out double result)
    {
        result = 0;
        try
        {
            result = new Parser(expr).Parse();
            return double.IsFinite(result);
        }
        catch { return false; }
    }

    public static string Format(double v) => v.ToString("0.##########", CultureInfo.CurrentCulture);

    sealed class Parser
    {
        readonly string _s; int _i;
        public Parser(string s) { _s = s; }

        public double Parse()
        {
            var v = Expr(); Skip();
            if (_i != _s.Length) throw new FormatException();
            return v;
        }

        void Skip() { while (_i < _s.Length && _s[_i] == ' ') _i++; }
        bool Match(char c) { Skip(); if (_i < _s.Length && _s[_i] == c) { _i++; return true; } return false; }

        double Expr()
        {
            var v = Term();
            while (true)
            {
                if (Match('+')) v += Term();
                else if (Match('-')) v -= Term();
                else return v;
            }
        }

        double Term()
        {
            var v = Unary();
            while (true)
            {
                if (Match('*') || Match('x') || Match('×')) v *= Unary();
                else if (Match('/') || Match('÷'))
                {
                    var d = Unary();
                    if (d == 0) throw new DivideByZeroException();
                    v /= d;
                }
                else return v;
            }
        }

        double Unary()
        {
            if (Match('-')) return -Unary();
            if (Match('+')) return Unary();
            return Pow();
        }

        double Pow()
        {
            var b = Atom();
            if (Match('^')) return Math.Pow(b, Unary()); // sağdan birleşimli
            return b;
        }

        double Atom()
        {
            Skip();
            if (Match('('))
            {
                var v = Expr();
                if (!Match(')')) throw new FormatException();
                return v;
            }
            int st = _i;
            while (_i < _s.Length && (char.IsDigit(_s[_i]) || _s[_i] == '.' || _s[_i] == ',')) _i++;
            if (st == _i) throw new FormatException();
            return double.Parse(_s.Substring(st, _i - st).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}

public sealed class CalculatorSearchProvider : ISearchProvider
{
    public string Name => "Hesap makinesi";
    public bool Supports(SearchCategory c) => c == SearchCategory.All || c == SearchCategory.Calc;

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, int limit, CancellationToken ct)
    {
        if (!Calculator.LooksLikeMath(query) || !Calculator.TryEval(query, out var v)) return SearchHelpers.Empty;
        var text = Calculator.Format(v);
        IReadOnlyList<SearchResult> r = new[]
        {
            new SearchResult { Title = "= " + text, Description = query.Trim(), Target = text, Kind = ResultKind.Calc, Category = SearchCategory.Calc, Score = 1000 }
        };
        return Task.FromResult(r);
    }
}
