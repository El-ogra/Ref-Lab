using System.Globalization;
using System.Text;
using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Rules;

/// <summary>
/// Evaluates the expression of a correction factor.
/// </summary>
/// <remarks>
/// <para>
/// The reference system applies a correction to a result: a literal factor, or
/// an expression over the other parameters of the test.
/// </para>
/// <para>
/// <b>The expression language is closed.</b> It is a grammar of numbers, of
/// named parameters, of the four arithmetic operators and of parentheses —
/// and nothing else. It is never an interpreter over arbitrary input, and it
/// cannot call anything, read anything or reach outside itself. An
/// expression that does not fit the grammar is refused.
/// </para>
/// </remarks>
public static class CorrectionExpression
{
    /// <summary>
    /// Evaluates an expression.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <param name="parameters">
    /// The values of the named parameters the expression refers to.
    /// </param>
    /// <returns>The value of the expression.</returns>
    /// <exception cref="InvalidPatientOrderException">
    /// The expression is empty, does not fit the grammar, refers to a
    /// parameter that has no value, or divides by zero.
    /// </exception>
    public static decimal Evaluate(
        string expression,
        IReadOnlyDictionary<string, decimal> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrWhiteSpace(expression))
        {
            throw new InvalidPatientOrderException("A correction factor must carry an expression.");
        }

        var parser = new Parser(expression, parameters);

        var value = parser.ParseExpression();

        parser.ExpectEnd();

        return value;
    }

    /// <summary>
    /// The parser of the closed grammar.
    /// </summary>
    private sealed class Parser
    {
        private readonly string _text;
        private readonly IReadOnlyDictionary<string, decimal> _parameters;
        private int _position;

        public Parser(string text, IReadOnlyDictionary<string, decimal> parameters)
        {
            _text = text;
            _parameters = parameters;
        }

        public decimal ParseExpression() => ParseTerm();

        public void ExpectEnd()
        {
            SkipWhiteSpace();

            if (_position != _text.Length)
            {
                throw new InvalidPatientOrderException(
                    $"The correction expression '{_text}' is not one the product understands.");
            }
        }

        private decimal ParseTerm()
        {
            var value = ParseFactor();

            while (true)
            {
                SkipWhiteSpace();

                if (_position >= _text.Length)
                {
                    return value;
                }

                var current = _text[_position];

                if (current == '+')
                {
                    _position++;
                    value += ParseFactor();
                    continue;
                }

                if (current == '-')
                {
                    _position++;
                    value -= ParseFactor();
                    continue;
                }

                return value;
            }
        }

        private decimal ParseFactor()
        {
            var value = ParseUnary();

            while (true)
            {
                SkipWhiteSpace();

                if (_position >= _text.Length)
                {
                    return value;
                }

                var current = _text[_position];

                if (current == '*')
                {
                    _position++;
                    value *= ParseUnary();
                    continue;
                }

                if (current == '/')
                {
                    _position++;
                    var divisor = ParseUnary();

                    if (divisor == 0m)
                    {
                        throw new InvalidPatientOrderException(
                            "A correction expression cannot divide by zero.");
                    }

                    value /= divisor;
                    continue;
                }

                return value;
            }
        }

        private decimal ParseUnary()
        {
            SkipWhiteSpace();

            if (_position >= _text.Length)
            {
                throw new InvalidPatientOrderException(
                    $"The correction expression '{_text}' is incomplete.");
            }

            var current = _text[_position];

            if (current == '-')
            {
                _position++;
                return -ParseUnary();
            }

            if (current == '+')
            {
                _position++;
                return ParseUnary();
            }

            if (current == '(')
            {
                _position++;

                var value = ParseExpression();

                SkipWhiteSpace();

                if (_position >= _text.Length || _text[_position] != ')')
                {
                    throw new InvalidPatientOrderException(
                        $"The correction expression '{_text}' has an unbalanced parenthesis.");
                }

                _position++;

                return value;
            }

            if (char.IsDigit(current) || current == '.')
            {
                return ParseNumber();
            }

            if (char.IsLetter(current) || current == '_')
            {
                return ParseParameter();
            }

            throw new InvalidPatientOrderException(
                $"The correction expression '{_text}' is not one the product understands.");
        }

        private decimal ParseNumber()
        {
            var start = _position;

            while (_position < _text.Length &&
                   (char.IsDigit(_text[_position]) || _text[_position] == '.'))
            {
                _position++;
            }

            var literal = _text[start.._position];

            if (!decimal.TryParse(literal, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            {
                throw new InvalidPatientOrderException(
                    $"The correction expression '{_text}' carries a number the product cannot read.");
            }

            return value;
        }

        private decimal ParseParameter()
        {
            var start = _position;

            while (_position < _text.Length &&
                   (char.IsLetterOrDigit(_text[_position]) || _text[_position] == '_'))
            {
                _position++;
            }

            var name = _text[start.._position];

            if (!_parameters.TryGetValue(name, out var value))
            {
                throw new InvalidPatientOrderException(
                    $"The correction expression refers to '{name}', which has no value.");
            }

            return value;
        }

        private void SkipWhiteSpace()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
            {
                _position++;
            }
        }
    }
}
