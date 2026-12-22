// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Globalization;
using System.Numerics;

/// <summary>
/// Renders a decimal as a reduced fraction, such as <c>1/2</c>, for test number types whose text must not
/// be readable as a decimal number.
/// </summary>
internal static class RationalText
{
	internal static string Of(decimal value)
	{
		// A decimal is a 96-bit integer over a power of ten; take both apart rather than multiplying back.
		int[] bits = decimal.GetBits(value);
		BigInteger magnitude = ((BigInteger)(uint)bits[2] << 64) | ((BigInteger)(uint)bits[1] << 32) | (uint)bits[0];
		BigInteger numerator = value < 0 ? -magnitude : magnitude;
		BigInteger denominator = BigInteger.Pow(10, value.Scale);
		BigInteger divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
		if (!divisor.IsZero)
		{
			numerator /= divisor;
			denominator /= divisor;
		}

		return string.Create(CultureInfo.InvariantCulture, $"{numerator}/{denominator}");
	}
}
