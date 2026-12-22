// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

/// <summary>
/// A self-converting number like <see cref="SelfConvertingNumber"/> that also implements
/// <see cref="IFloatingPointConstants{TSelf}"/>, without being <see cref="IFloatingPoint{TSelf}"/>, and whose
/// text is a fraction that <c>"R"</c> parsing can't read back (#208).
/// </summary>
/// <param name="Value">The value it holds.</param>
/// <param name="CanConvert">Whether it can convert itself to <see cref="PreciseNumber"/>.</param>
internal readonly record struct ConstantsOnlyRationalNumber(decimal Value, bool CanConvert) : INumber<ConstantsOnlyRationalNumber>, IFloatingPointConstants<ConstantsOnlyRationalNumber>
{
	public static ConstantsOnlyRationalNumber One => new(1m, true);
	public static int Radix => 10;
	public static ConstantsOnlyRationalNumber Zero => new(0m, true);
	public static ConstantsOnlyRationalNumber AdditiveIdentity => Zero;
	public static ConstantsOnlyRationalNumber MultiplicativeIdentity => One;

	private ConstantsOnlyRationalNumber With(decimal value) => new(value, CanConvert);

	public static bool TryConvertToChecked<TOther>(ConstantsOnlyRationalNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther>
	{
		if (value.CanConvert && typeof(TOther) == typeof(PreciseNumber))
		{
			result = (TOther)(object)value.Value.ToPreciseNumber();
			return true;
		}

		result = default;
		return false;
	}

	public static bool TryConvertToSaturating<TOther>(ConstantsOnlyRationalNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> => TryConvertToChecked(value, out result);

	public static bool TryConvertToTruncating<TOther>(ConstantsOnlyRationalNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> => TryConvertToChecked(value, out result);

	public static bool TryConvertFromChecked<TOther>(TOther value, out ConstantsOnlyRationalNumber result)
		where TOther : INumberBase<TOther>
	{
		result = default;
		return false;
	}

	public static bool TryConvertFromSaturating<TOther>(TOther value, out ConstantsOnlyRationalNumber result)
		where TOther : INumberBase<TOther> => TryConvertFromChecked(value, out result);

	public static bool TryConvertFromTruncating<TOther>(TOther value, out ConstantsOnlyRationalNumber result)
		where TOther : INumberBase<TOther> => TryConvertFromChecked(value, out result);

	public static ConstantsOnlyRationalNumber Abs(ConstantsOnlyRationalNumber value) => value.With(Math.Abs(value.Value));
	public static bool IsCanonical(ConstantsOnlyRationalNumber value) => true;
	public static bool IsComplexNumber(ConstantsOnlyRationalNumber value) => false;
	public static bool IsEvenInteger(ConstantsOnlyRationalNumber value) => decimal.IsEvenInteger(value.Value);
	public static bool IsFinite(ConstantsOnlyRationalNumber value) => true;
	public static bool IsImaginaryNumber(ConstantsOnlyRationalNumber value) => false;
	public static bool IsInfinity(ConstantsOnlyRationalNumber value) => false;
	public static bool IsInteger(ConstantsOnlyRationalNumber value) => decimal.IsInteger(value.Value);
	public static bool IsNaN(ConstantsOnlyRationalNumber value) => false;
	public static bool IsNegative(ConstantsOnlyRationalNumber value) => decimal.IsNegative(value.Value);
	public static bool IsNegativeInfinity(ConstantsOnlyRationalNumber value) => false;
	public static bool IsNormal(ConstantsOnlyRationalNumber value) => value.Value != 0m;
	public static bool IsOddInteger(ConstantsOnlyRationalNumber value) => decimal.IsOddInteger(value.Value);
	public static bool IsPositive(ConstantsOnlyRationalNumber value) => decimal.IsPositive(value.Value);
	public static bool IsPositiveInfinity(ConstantsOnlyRationalNumber value) => false;
	public static bool IsRealNumber(ConstantsOnlyRationalNumber value) => true;
	public static bool IsSubnormal(ConstantsOnlyRationalNumber value) => false;
	public static bool IsZero(ConstantsOnlyRationalNumber value) => value.Value == 0m;
	public static ConstantsOnlyRationalNumber MaxMagnitude(ConstantsOnlyRationalNumber x, ConstantsOnlyRationalNumber y) => x.With(decimal.MaxMagnitude(x.Value, y.Value));
	public static ConstantsOnlyRationalNumber MaxMagnitudeNumber(ConstantsOnlyRationalNumber x, ConstantsOnlyRationalNumber y) => MaxMagnitude(x, y);
	public static ConstantsOnlyRationalNumber MinMagnitude(ConstantsOnlyRationalNumber x, ConstantsOnlyRationalNumber y) => x.With(decimal.MinMagnitude(x.Value, y.Value));
	public static ConstantsOnlyRationalNumber MinMagnitudeNumber(ConstantsOnlyRationalNumber x, ConstantsOnlyRationalNumber y) => MinMagnitude(x, y);

	public static ConstantsOnlyRationalNumber Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => new(decimal.Parse(s, style, provider), true);
	public static ConstantsOnlyRationalNumber Parse(string s, NumberStyles style, IFormatProvider? provider) => new(decimal.Parse(s, style, provider), true);
	public static ConstantsOnlyRationalNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(decimal.Parse(s, provider), true);
	public static ConstantsOnlyRationalNumber Parse(string s, IFormatProvider? provider) => new(decimal.Parse(s, provider), true);

	public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out ConstantsOnlyRationalNumber result)
	{
		bool parsed = decimal.TryParse(s, style, provider, out decimal value);
		result = new(value, true);
		return parsed;
	}

	public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out ConstantsOnlyRationalNumber result) =>
		TryParse(s.AsSpan(), style, provider, out result);

	public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ConstantsOnlyRationalNumber result) =>
		TryParse(s, NumberStyles.Number, provider, out result);

	public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ConstantsOnlyRationalNumber result) =>
		TryParse(s.AsSpan(), NumberStyles.Number, provider, out result);

	public int CompareTo(object? obj) => obj is ConstantsOnlyRationalNumber other ? CompareTo(other) : 1;
	public int CompareTo(ConstantsOnlyRationalNumber other) => Value.CompareTo(other.Value);
	// Renders as a fraction, whatever the format asks for, so a value sent through text with "R"
	// does not parse back: ½ is "1/2".
	public string ToString(string? format, IFormatProvider? formatProvider) => RationalText.Of(Value);

	public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
	{
		string text = RationalText.Of(Value);
		charsWritten = text.Length <= destination.Length ? text.Length : 0;
		return text.AsSpan().TryCopyTo(destination);
	}

	public static ConstantsOnlyRationalNumber operator +(ConstantsOnlyRationalNumber value) => value;
	public static ConstantsOnlyRationalNumber operator -(ConstantsOnlyRationalNumber value) => value.With(-value.Value);
	public static ConstantsOnlyRationalNumber operator +(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.With(left.Value + right.Value);
	public static ConstantsOnlyRationalNumber operator -(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.With(left.Value - right.Value);
	public static ConstantsOnlyRationalNumber operator *(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.With(left.Value * right.Value);
	public static ConstantsOnlyRationalNumber operator /(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.With(left.Value / right.Value);
	public static ConstantsOnlyRationalNumber operator %(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.With(left.Value % right.Value);
	public static ConstantsOnlyRationalNumber operator ++(ConstantsOnlyRationalNumber value) => value.With(value.Value + 1m);
	public static ConstantsOnlyRationalNumber operator --(ConstantsOnlyRationalNumber value) => value.With(value.Value - 1m);
	public static bool operator <(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.Value < right.Value;
	public static bool operator >(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.Value > right.Value;
	public static bool operator <=(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.Value <= right.Value;
	public static bool operator >=(ConstantsOnlyRationalNumber left, ConstantsOnlyRationalNumber right) => left.Value >= right.Value;

	public static ConstantsOnlyRationalNumber E => new((decimal)Math.E, true);
	public static ConstantsOnlyRationalNumber Pi => new((decimal)Math.PI, true);
	public static ConstantsOnlyRationalNumber Tau => new((decimal)Math.Tau, true);
}
