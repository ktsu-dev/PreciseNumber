// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber;

using System;
using System.Globalization;
using System.Numerics;
using System.Text;

/// <summary>
/// The standard numeric format strings other than the general one: fixed point (<c>F</c>), number
/// (<c>N</c>), scientific (<c>E</c>), round trip (<c>R</c>) and general with a precision (<c>G</c><i>n</i>).
/// </summary>
/// <remarks>
/// Each specifier means what it means for <see cref="decimal"/>, worked on the exact digits rather
/// than through a binary type, and rounds half away from zero like <see cref="Round(int)"/>. Custom
/// format strings such as <c>0.00</c> are not supported and throw a <see cref="FormatException"/>
/// that names the ones that are.
/// </remarks>
public readonly partial record struct PreciseNumber
{
	/// <summary>
	/// The largest precision a standard format string accepts, matching the runtime's own limit.
	/// </summary>
	private const int MaxFormatPrecision = 999_999_999;

	/// <summary>
	/// The default number of fractional digits <c>E</c> writes when no precision is given.
	/// </summary>
	private const int DefaultScientificPrecision = 6;

	/// <summary>
	/// The fewest digits <c>E</c> writes for the exponent, matching the runtime's own types.
	/// </summary>
	private const int MinScientificExponentDigits = 3;

	/// <summary>
	/// The fewest digits <c>G</c><i>n</i> writes for the exponent when it switches to scientific
	/// notation, matching the runtime's own types (<c>1.2E+04</c>).
	/// </summary>
	private const int MinGeneralExponentDigits = 2;

	/// <summary>
	/// The smallest scientific exponent <c>G</c><i>n</i> still writes in fixed point, matching the
	/// runtime's own types: <c>0.0001</c> stays fixed and <c>0.00001</c> becomes <c>1E-05</c>.
	/// </summary>
	private const int MinGeneralFixedPointExponent = -4;

	/// <summary>
	/// Returns whether a format string asks for the general, shortest exact rendering that
	/// <see cref="TryFormat"/> writes directly: empty, <c>G</c>, <c>G0</c> or <c>R</c>.
	/// </summary>
	/// <param name="format">The format string.</param>
	/// <returns><see langword="true"/> when the format is the plain general one.</returns>
	private static bool IsPlainGeneralFormat(ReadOnlySpan<char> format) =>
		format.IsEmpty
		|| format.Equals("G", StringComparison.OrdinalIgnoreCase)
		|| format.Equals("G0", StringComparison.OrdinalIgnoreCase)
		|| format.Equals("R", StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Renders this number with a standard format string other than the plain general one.
	/// </summary>
	/// <param name="format">The format string.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	/// <returns>The rendered text.</returns>
	/// <exception cref="FormatException">Thrown when the format string is not one of the supported standard formats.</exception>
	/// <exception cref="OverflowException">Thrown when the text would be longer than any string can hold.</exception>
	private string FormatStandard(ReadOnlySpan<char> format, NumberFormatInfo numberFormat)
	{
		if (!TryParseStandardFormat(format, out char specifier, out int? precision))
		{
			throw new FormatException(
				$"Format string '{format}' is not supported. PreciseNumber supports the standard formats G, R, F, N and E, each optionally followed by a precision such as F2.");
		}

		return char.ToUpperInvariant(specifier) switch
		{
			'F' => FormatFixedPoint(precision ?? numberFormat.NumberDecimalDigits, numberFormat, grouped: false),
			'N' => FormatFixedPoint(precision ?? numberFormat.NumberDecimalDigits, numberFormat, grouped: true),
			'E' => FormatScientific(precision ?? DefaultScientificPrecision, specifier, numberFormat),
			_ => FormatGeneralWithPrecision(precision ?? 0, specifier, numberFormat),
		};
	}

	/// <summary>
	/// Splits a standard format string into its specifier and optional precision.
	/// </summary>
	/// <param name="format">The format string.</param>
	/// <param name="specifier">The specifier letter, as written.</param>
	/// <param name="precision">The precision, or <see langword="null"/> when none was given.</param>
	/// <returns><see langword="true"/> when the format is one of the supported standard formats.</returns>
	private static bool TryParseStandardFormat(ReadOnlySpan<char> format, out char specifier, out int? precision)
	{
		specifier = default;
		precision = null;
		if (format.IsEmpty || char.ToUpperInvariant(format[0]) is not ('F' or 'N' or 'E' or 'G' or 'R'))
		{
			return false;
		}

		specifier = format[0];
		ReadOnlySpan<char> digits = format[1..];
		if (digits.IsEmpty)
		{
			return true;
		}

		// R takes no precision, as with the runtime's own types.
		if (char.ToUpperInvariant(specifier) == 'R'
			|| !int.TryParse(digits, NumberStyles.None, InvariantCulture, out int parsed)
			|| parsed > MaxFormatPrecision)
		{
			return false;
		}

		precision = parsed;
		return true;
	}

	/// <summary>
	/// Renders the <c>F</c> and <c>N</c> formats: rounded to <paramref name="precision"/> fractional
	/// digits and padded out to exactly that many.
	/// </summary>
	/// <param name="precision">The number of fractional digits.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	/// <param name="grouped">Whether to group the integral digits and apply the culture's negative pattern, as <c>N</c> does.</param>
	/// <returns>The rendered text.</returns>
	private string FormatFixedPoint(int precision, NumberFormatInfo numberFormat, bool grouped)
	{
		PreciseNumber rounded = Round(precision);
		string digits = BigInteger.Abs(rounded.Significand).ToString(InvariantCulture);

		// Rounding leaves at most precision fractional digits, so the exponent is no lower than
		// -precision and the fraction only ever needs padding on the right.
		long integralLength;
		long fractionalLength;
		if (rounded.Significand.IsZero || rounded.Exponent >= 0)
		{
			integralLength = rounded.Significand.IsZero ? 1 : digits.Length + (long)rounded.Exponent;
			fractionalLength = 0;
		}
		else
		{
			fractionalLength = -(long)rounded.Exponent;
			integralLength = long.Max(digits.Length - fractionalLength, 1);
		}

		string decimalSeparator = numberFormat.NumberDecimalSeparator;
		long bound = (integralLength * (1 + numberFormat.NumberGroupSeparator.Length))
			+ precision
			+ decimalSeparator.Length
			+ numberFormat.NegativeSign.Length
			+ 4;
		ThrowIfLongerThanAnyString(bound);

		string integral = IntegralDigits(rounded, digits, fractionalLength);

		StringBuilder body = new((int)bound);
		if (grouped)
		{
			AppendGrouped(body, integral, numberFormat);
		}
		else
		{
			_ = body.Append(integral);
		}

		if (precision > 0)
		{
			_ = body.Append(decimalSeparator);
			if (fractionalLength > 0)
			{
				int written = (int)long.Min(digits.Length, fractionalLength);
				_ = body.Append('0', (int)(fractionalLength - written))
					.Append(digits, digits.Length - written, written);
			}

			_ = body.Append('0', (int)(precision - fractionalLength));
		}

		return rounded.Significand.Sign < 0
			? ApplyNegativePattern(body.ToString(), numberFormat, grouped)
			: body.ToString();
	}

	/// <summary>
	/// Returns the integral digits of a number rounded for fixed point, with a single "0" when it has none.
	/// </summary>
	/// <param name="rounded">The rounded number.</param>
	/// <param name="digits">The digits of its significand's magnitude.</param>
	/// <param name="fractionalLength">How many of those digits fall after the decimal separator.</param>
	/// <returns>The integral digits.</returns>
	private static string IntegralDigits(PreciseNumber rounded, string digits, long fractionalLength)
	{
		if (rounded.Significand.IsZero || digits.Length <= fractionalLength)
		{
			return "0";
		}

		return rounded.Exponent >= 0
			? digits + new string('0', rounded.Exponent)
			: digits[..(int)(digits.Length - fractionalLength)];
	}

	/// <summary>
	/// Marks a rendered magnitude as negative, with the culture's number negative pattern for <c>N</c>
	/// and a leading negative sign for <c>F</c>.
	/// </summary>
	/// <param name="body">The rendered magnitude.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	/// <param name="grouped">Whether this is the <c>N</c> format.</param>
	/// <returns>The negative rendering.</returns>
	private static string ApplyNegativePattern(string body, NumberFormatInfo numberFormat, bool grouped)
	{
		string sign = numberFormat.NegativeSign;
		return !grouped
			? sign + body
			: numberFormat.NumberNegativePattern switch
			{
				0 => $"({body})",
				2 => $"{sign} {body}",
				3 => $"{body}{sign}",
				4 => $"{body} {sign}",
				_ => sign + body,
			};
	}

	/// <summary>
	/// Appends integral digits with the culture's group separator between groups.
	/// </summary>
	/// <param name="builder">The builder to append to.</param>
	/// <param name="integral">The integral digits, most significant first.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	private static void AppendGrouped(StringBuilder builder, string integral, NumberFormatInfo numberFormat)
	{
		int[] groupSizes = numberFormat.NumberGroupSizes;
		string separator = numberFormat.NumberGroupSeparator;

		// Group boundaries are counted from the right. The last size repeats, and a size of zero
		// leaves everything to its left in one group.
		Span<int> boundaries = integral.Length <= 256 ? stackalloc int[integral.Length] : new int[integral.Length];
		int boundaryCount = 0;
		int position = integral.Length;
		int sizeIndex = 0;
		while (groupSizes.Length > 0)
		{
			int size = groupSizes[sizeIndex];
			if (size <= 0 || position - size <= 0)
			{
				break;
			}

			position -= size;
			boundaries[boundaryCount++] = position;
			sizeIndex = int.Min(sizeIndex + 1, groupSizes.Length - 1);
		}

		int start = 0;
		for (int i = boundaryCount - 1; i >= 0; i--)
		{
			_ = builder.Append(integral, start, boundaries[i] - start).Append(separator);
			start = boundaries[i];
		}

		_ = builder.Append(integral, start, integral.Length - start);
	}

	/// <summary>
	/// Renders the <c>E</c> format: one digit before the separator, <paramref name="precision"/>
	/// after it, then the exponent with a sign and at least three digits.
	/// </summary>
	/// <param name="precision">The number of fractional digits.</param>
	/// <param name="specifier">The specifier as written, whose case the exponent marker follows.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	/// <returns>The rendered text.</returns>
	private string FormatScientific(int precision, char specifier, NumberFormatInfo numberFormat)
	{
		long bound = (long)precision
			+ numberFormat.NegativeSign.Length
			+ numberFormat.NumberDecimalSeparator.Length
			+ numberFormat.PositiveSign.Length
			+ 16;
		ThrowIfLongerThanAnyString(bound);

		string digits;
		long exponent;
		if (Significand.IsZero)
		{
			digits = "0";
			exponent = 0;
		}
		else
		{
			BigInteger magnitude = BigInteger.Abs(Significand);
			exponent = (long)Exponent + SignificantDigits - 1;
			int kept = precision + 1;
			if (SignificantDigits > kept)
			{
				magnitude = DropDigitsRoundingHalfAwayFromZero(magnitude, SignificantDigits - kept);
			}

			digits = magnitude.ToString(InvariantCulture);

			// Rounding 9.99… up carries into a new leading digit, a one followed only by zeros, which
			// moves the exponent and leaves one digit more than was kept.
			if (digits.Length > kept)
			{
				digits = digits[..kept];
				exponent++;
			}
		}

		StringBuilder builder = new((int)bound);
		if (Significand.Sign < 0)
		{
			_ = builder.Append(numberFormat.NegativeSign);
		}

		_ = builder.Append(digits[0]);
		if (precision > 0)
		{
			_ = builder.Append(numberFormat.NumberDecimalSeparator)
				.Append(digits, 1, digits.Length - 1)
				.Append('0', precision - (digits.Length - 1));
		}

		_ = builder.Append(char.IsLower(specifier) ? 'e' : 'E')
			.Append(exponent < 0 ? numberFormat.NegativeSign : numberFormat.PositiveSign)
			.Append(long.Abs(exponent).ToString(InvariantCulture).PadLeft(MinScientificExponentDigits, '0'));
		return builder.ToString();
	}

	/// <summary>
	/// Renders the <c>G</c> format with a precision: reduced to that many significant digits, then
	/// written in scientific notation when its exponent is at least the precision or below -4, as
	/// <see cref="decimal"/> and <see cref="double"/> do, and like the plain general format otherwise.
	/// </summary>
	/// <param name="precision">The number of significant digits, where zero keeps them all.</param>
	/// <param name="specifier">The specifier as written, whose case the exponent marker follows.</param>
	/// <param name="numberFormat">The culture's number formatting information.</param>
	/// <returns>The rendered text.</returns>
	/// <remarks>
	/// Switching to scientific notation is what keeps the text as short as the precision asks for:
	/// written in fixed point, <c>1e2000000000</c> at <c>G5</c> would expand two billion digits.
	/// </remarks>
	private string FormatGeneralWithPrecision(int precision, char specifier, NumberFormatInfo numberFormat)
	{
		PreciseNumber reduced = precision > 0 ? ReduceSignificance(precision) : this;
		if (precision == 0 || reduced.Significand.IsZero)
		{
			return ToString(reduced, null, numberFormat);
		}

		long exponent = (long)reduced.Exponent + reduced.SignificantDigits - 1;
		if (exponent < precision && exponent >= MinGeneralFixedPointExponent)
		{
			return ToString(reduced, null, numberFormat);
		}

		string digits = BigInteger.Abs(reduced.Significand).ToString(InvariantCulture).TrimEnd('0');
		StringBuilder builder = new(digits.Length + 24);
		if (reduced.Significand.Sign < 0)
		{
			_ = builder.Append(numberFormat.NegativeSign);
		}

		_ = builder.Append(digits[0]);
		if (digits.Length > 1)
		{
			_ = builder.Append(numberFormat.NumberDecimalSeparator).Append(digits, 1, digits.Length - 1);
		}

		_ = builder.Append(char.IsLower(specifier) ? 'e' : 'E')
			.Append(exponent < 0 ? numberFormat.NegativeSign : numberFormat.PositiveSign)
			.Append(long.Abs(exponent).ToString(InvariantCulture).PadLeft(MinGeneralExponentDigits, '0'));
		return builder.ToString();
	}

	/// <summary>
	/// Throws when a rendering would be longer than any string can hold.
	/// </summary>
	/// <param name="length">An upper bound on the rendering's length.</param>
	/// <exception cref="OverflowException">Thrown when <paramref name="length"/> exceeds <see cref="Array.MaxLength"/>.</exception>
	private static void ThrowIfLongerThanAnyString(long length)
	{
		if (length > Array.MaxLength)
		{
			throw new OverflowException("The formatted text would be longer than a string can hold.");
		}
	}
}
