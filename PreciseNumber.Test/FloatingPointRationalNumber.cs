// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

/// <summary>
/// A self-converting number like <see cref="SelfConvertingNumber"/> that implements
/// <see cref="IFloatingPoint{TSelf}"/>, and whose text is a fraction that <c>"R"</c> parsing can't read
/// back (#208).
/// </summary>
/// <param name="Value">The value it holds.</param>
/// <param name="CanConvert">Whether it can convert itself to <see cref="PreciseNumber"/>.</param>
internal readonly record struct FloatingPointRationalNumber(decimal Value, bool CanConvert) : INumber<FloatingPointRationalNumber>, IFloatingPoint<FloatingPointRationalNumber>
{
	public static FloatingPointRationalNumber One => new(1m, true);
	public static int Radix => 10;
	public static FloatingPointRationalNumber Zero => new(0m, true);
	public static FloatingPointRationalNumber AdditiveIdentity => Zero;
	public static FloatingPointRationalNumber MultiplicativeIdentity => One;

	private FloatingPointRationalNumber With(decimal value) => new(value, CanConvert);

	public static bool TryConvertToChecked<TOther>(FloatingPointRationalNumber value, [MaybeNullWhen(false)] out TOther result)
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

	public static bool TryConvertToSaturating<TOther>(FloatingPointRationalNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> => TryConvertToChecked(value, out result);

	public static bool TryConvertToTruncating<TOther>(FloatingPointRationalNumber value, [MaybeNullWhen(false)] out TOther result)
		where TOther : INumberBase<TOther> => TryConvertToChecked(value, out result);

	public static bool TryConvertFromChecked<TOther>(TOther value, out FloatingPointRationalNumber result)
		where TOther : INumberBase<TOther>
	{
		result = default;
		return false;
	}

	public static bool TryConvertFromSaturating<TOther>(TOther value, out FloatingPointRationalNumber result)
		where TOther : INumberBase<TOther> => TryConvertFromChecked(value, out result);

	public static bool TryConvertFromTruncating<TOther>(TOther value, out FloatingPointRationalNumber result)
		where TOther : INumberBase<TOther> => TryConvertFromChecked(value, out result);

	public static FloatingPointRationalNumber Abs(FloatingPointRationalNumber value) => value.With(Math.Abs(value.Value));
	public static bool IsCanonical(FloatingPointRationalNumber value) => true;
	public static bool IsComplexNumber(FloatingPointRationalNumber value) => false;
	public static bool IsEvenInteger(FloatingPointRationalNumber value) => decimal.IsEvenInteger(value.Value);
	public static bool IsFinite(FloatingPointRationalNumber value) => true;
	public static bool IsImaginaryNumber(FloatingPointRationalNumber value) => false;
	public static bool IsInfinity(FloatingPointRationalNumber value) => false;
	public static bool IsInteger(FloatingPointRationalNumber value) => decimal.IsInteger(value.Value);
	public static bool IsNaN(FloatingPointRationalNumber value) => false;
	public static bool IsNegative(FloatingPointRationalNumber value) => decimal.IsNegative(value.Value);
	public static bool IsNegativeInfinity(FloatingPointRationalNumber value) => false;
	public static bool IsNormal(FloatingPointRationalNumber value) => value.Value != 0m;
	public static bool IsOddInteger(FloatingPointRationalNumber value) => decimal.IsOddInteger(value.Value);
	public static bool IsPositive(FloatingPointRationalNumber value) => decimal.IsPositive(value.Value);
	public static bool IsPositiveInfinity(FloatingPointRationalNumber value) => false;
	public static bool IsRealNumber(FloatingPointRationalNumber value) => true;
	public static bool IsSubnormal(FloatingPointRationalNumber value) => false;
	public static bool IsZero(FloatingPointRationalNumber value) => value.Value == 0m;
	public static FloatingPointRationalNumber MaxMagnitude(FloatingPointRationalNumber x, FloatingPointRationalNumber y) => x.With(decimal.MaxMagnitude(x.Value, y.Value));
	public static FloatingPointRationalNumber MaxMagnitudeNumber(FloatingPointRationalNumber x, FloatingPointRationalNumber y) => MaxMagnitude(x, y);
	public static FloatingPointRationalNumber MinMagnitude(FloatingPointRationalNumber x, FloatingPointRationalNumber y) => x.With(decimal.MinMagnitude(x.Value, y.Value));
	public static FloatingPointRationalNumber MinMagnitudeNumber(FloatingPointRationalNumber x, FloatingPointRationalNumber y) => MinMagnitude(x, y);

	public static FloatingPointRationalNumber Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider) => new(decimal.Parse(s, style, provider), true);
	public static FloatingPointRationalNumber Parse(string s, NumberStyles style, IFormatProvider? provider) => new(decimal.Parse(s, style, provider), true);
	public static FloatingPointRationalNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(decimal.Parse(s, provider), true);
	public static FloatingPointRationalNumber Parse(string s, IFormatProvider? provider) => new(decimal.Parse(s, provider), true);

	public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out FloatingPointRationalNumber result)
	{
		bool parsed = decimal.TryParse(s, style, provider, out decimal value);
		result = new(value, true);
		return parsed;
	}

	public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out FloatingPointRationalNumber result) =>
		TryParse(s.AsSpan(), style, provider, out result);

	public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out FloatingPointRationalNumber result) =>
		TryParse(s, NumberStyles.Number, provider, out result);

	public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out FloatingPointRationalNumber result) =>
		TryParse(s.AsSpan(), NumberStyles.Number, provider, out result);

	public int CompareTo(object? obj) => obj is FloatingPointRationalNumber other ? CompareTo(other) : 1;
	public int CompareTo(FloatingPointRationalNumber other) => Value.CompareTo(other.Value);
	// Renders as a fraction, whatever the format asks for, so a value sent through text with "R"
	// does not parse back: ½ is "1/2".
	public string ToString(string? format, IFormatProvider? formatProvider) => RationalText.Of(Value);

	public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
	{
		string text = RationalText.Of(Value);
		charsWritten = text.Length <= destination.Length ? text.Length : 0;
		return text.AsSpan().TryCopyTo(destination);
	}

	public static FloatingPointRationalNumber operator +(FloatingPointRationalNumber value) => value;
	public static FloatingPointRationalNumber operator -(FloatingPointRationalNumber value) => value.With(-value.Value);
	public static FloatingPointRationalNumber operator +(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.With(left.Value + right.Value);
	public static FloatingPointRationalNumber operator -(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.With(left.Value - right.Value);
	public static FloatingPointRationalNumber operator *(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.With(left.Value * right.Value);
	public static FloatingPointRationalNumber operator /(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.With(left.Value / right.Value);
	public static FloatingPointRationalNumber operator %(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.With(left.Value % right.Value);
	public static FloatingPointRationalNumber operator ++(FloatingPointRationalNumber value) => value.With(value.Value + 1m);
	public static FloatingPointRationalNumber operator --(FloatingPointRationalNumber value) => value.With(value.Value - 1m);
	public static bool operator <(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.Value < right.Value;
	public static bool operator >(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.Value > right.Value;
	public static bool operator <=(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.Value <= right.Value;
	public static bool operator >=(FloatingPointRationalNumber left, FloatingPointRationalNumber right) => left.Value >= right.Value;

	public static FloatingPointRationalNumber E => new((decimal)Math.E, true);
	public static FloatingPointRationalNumber Pi => new((decimal)Math.PI, true);
	public static FloatingPointRationalNumber Tau => new((decimal)Math.Tau, true);
	public static FloatingPointRationalNumber NegativeOne => new(-1m, true);

	public static FloatingPointRationalNumber Round(FloatingPointRationalNumber x, int digits, MidpointRounding mode) => x.With(decimal.Round(x.Value, digits, mode));

	public int GetExponentByteCount() => 1;
	public int GetExponentShortestBitLength() => 8;
	public int GetSignificandBitLength() => 96;
	public int GetSignificandByteCount() => 12;

	public bool TryWriteExponentBigEndian(Span<byte> destination, out int bytesWritten) => TryWriteNothing(out bytesWritten);
	public bool TryWriteExponentLittleEndian(Span<byte> destination, out int bytesWritten) => TryWriteNothing(out bytesWritten);
	public bool TryWriteSignificandBigEndian(Span<byte> destination, out int bytesWritten) => TryWriteNothing(out bytesWritten);
	public bool TryWriteSignificandLittleEndian(Span<byte> destination, out int bytesWritten) => TryWriteNothing(out bytesWritten);

	private static bool TryWriteNothing(out int bytesWritten)
	{
		bytesWritten = 0;
		return false;
	}
}
