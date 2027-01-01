// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber;

using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;

/// <summary>
/// Represents a decimal number of arbitrary precision as <c>significand × 10^exponent</c>.
/// </summary>
/// <remarks>
/// A value type. Its <see langword="default"/> value is <see cref="Zero"/>, so an uninitialized field or
/// array element is a valid number rather than a hazard.
/// </remarks>
[DebuggerDisplay("{Significand}e{Exponent}")]
public readonly partial record struct PreciseNumber
	: INumber<PreciseNumber>
{
	private const int Base10 = 10;

	/// <summary>
	/// Largest character buffer that is taken from the stack before falling back to the array pool.
	/// </summary>
	private const int MaxStackAllocChars = 256;

	/// <summary>
	/// Number of powers of ten pre-computed when the type is first used.
	/// </summary>
	private const int Pow10InitialCacheSize = 128;

	/// <summary>
	/// Ceiling on the power of ten cache. Beyond this, powers are computed per call rather than
	/// retained, so that one extreme exponent cannot leave a large cache behind.
	/// </summary>
	private const int Pow10MaxCacheSize = 1024;

	/// <summary>
	/// log10(2), used to derive a decimal digit count from a binary bit length.
	/// </summary>
	private const double Log10Of2 = 0.3010299956639812;

	/// <summary>
	/// The message carried by the <see cref="FormatException"/> that parsing throws.
	/// </summary>
	private const string InvalidFormatMessage = "Input string was not in a correct format.";

	/// <summary>
	/// The rendered spaces a culture may put between a currency symbol and the number, as Windows' de-DE does in
	/// <c>1.234,50 €</c> with U+00A0. They are accepted next to the symbol whatever the style. An ordinary space or
	/// other white space there is accepted only as <see cref="NumberStyles.AllowLeadingWhite"/> and
	/// <see cref="NumberStyles.AllowTrailingWhite"/> allow it, as the BCL parsers do.
	/// </summary>
	private const string CurrencySymbolSpaces = "\u00A0\u202F";

	/// <summary>The rendered spaces of <see cref="CurrencySymbolSpaces"/> and the white space of <see cref="AllowedWhite"/>.</summary>
	private const string CurrencySymbolSpacesAndWhite = CurrencySymbolSpaces + AllowedWhite;

	private const string UnsupportedParseStylesMessage = "The number styles AllowHexSpecifier and AllowBinarySpecifier are not supported by PreciseNumber.";

#if NET8_0_OR_GREATER
	private const NumberStyles UnsupportedParseStyles = NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier;
#else
	// NumberStyles.AllowBinarySpecifier arrived in .NET 8, but a caller on net7.0 can still pass its value.
	private const NumberStyles UnsupportedParseStyles = NumberStyles.AllowHexSpecifier | (NumberStyles)0x400;
#endif

	/// <summary>
	/// The fewest significant digits <see cref="Divide(PreciseNumber, PreciseNumber)"/> produces
	/// when a quotient does not terminate.
	/// </summary>
	public const int MinimumDivisionPrecision = 50;

	/// <summary>
	/// Pre-computed powers of ten, grown on demand. Declared before any other static state so
	/// that the static constants below can rely on it while they are being initialized.
	/// </summary>
	/// <remarks>
	/// Growing replaces the array rather than filling the existing one. A <see cref="BigInteger"/>
	/// is a multi-field struct, so writing one into a shared array is not atomic and a concurrent
	/// reader could observe it half written. Publishing an already populated array through a
	/// single reference assignment cannot tear, and two threads growing at once simply build two
	/// correct arrays, one of which wins.
	/// </remarks>
	private static BigInteger[] pow10Cache = BuildPow10Cache(Pow10InitialCacheSize, []);

	/// <summary>
	/// Builds a power of ten cache of the given size, reusing the entries already computed.
	/// </summary>
	/// <param name="size">The number of powers the new cache should hold.</param>
	/// <param name="existing">The entries to carry over, which must be a prefix of the new cache.</param>
	/// <returns>The populated cache.</returns>
	private static BigInteger[] BuildPow10Cache(int size, BigInteger[] existing)
	{
		BigInteger[] cache = new BigInteger[size];
		existing.CopyTo(cache, 0);

		BigInteger value = existing.Length == 0 ? BigInteger.One : existing[^1] * Base10;
		for (int i = existing.Length; i < size; i++)
		{
			cache[i] = value;
			value *= Base10;
		}

		return cache;
	}

	/// <summary>
	/// Raises ten to the specified non-negative power, serving it from a cache.
	/// </summary>
	/// <param name="exponent">The power to raise ten to.</param>
	/// <returns>Ten raised to <paramref name="exponent"/>.</returns>
	internal static BigInteger Pow10(int exponent)
	{
		BigInteger[] cache = pow10Cache;
		return (uint)exponent < (uint)cache.Length
			? cache[exponent]
			: GrowCacheAndGetPow10(exponent, cache);
	}

	/// <summary>
	/// Extends the power of ten cache to cover an exponent it does not yet reach.
	/// </summary>
	/// <param name="exponent">The power to raise ten to.</param>
	/// <param name="current">The cache as it was read by the caller.</param>
	/// <returns>Ten raised to <paramref name="exponent"/>.</returns>
	/// <remarks>
	/// Every digit count and every exponent alignment needs a power of ten, so a value wider than
	/// the cache would otherwise pay for a fresh <see cref="BigInteger.Pow"/> on every single
	/// operation. That produced a cliff at the cache boundary rather than a gradual slope.
	/// </remarks>
	private static BigInteger GrowCacheAndGetPow10(int exponent, BigInteger[] current)
	{
		if (exponent is < 0 or > Pow10MaxCacheSize)
		{
			return BigInteger.Pow(Base10, exponent);
		}

		int size = Math.Min(Math.Max(current.Length * 2, exponent + 1), Pow10MaxCacheSize + 1);
		BigInteger[] grown = BuildPow10Cache(size, current);
		pow10Cache = grown;
		return grown[exponent];
	}

	/// <summary>
	/// Counts the decimal digits in the absolute value of a <see cref="BigInteger"/>.
	/// </summary>
	/// <param name="value">The value to count the digits of.</param>
	/// <returns>The number of decimal digits, or zero when <paramref name="value"/> is zero.</returns>
	/// <remarks>
	/// Derives an estimate from the bit length in constant time and corrects it with at most a
	/// couple of comparisons, rather than dividing the value down one digit at a time.
	/// </remarks>
	internal static int CountDigits(BigInteger value)
	{
		if (value.IsZero)
		{
			return 0;
		}

		BigInteger magnitude = BigInteger.Abs(value);
		long bitLength = magnitude.GetBitLength();

		// 2^(bitLength - 1) <= magnitude, so this never overestimates the digit count.
		int digits = (int)((bitLength - 1) * Log10Of2) + 1;

		while (digits > 1 && magnitude < Pow10(digits - 1))
		{
			digits--;
		}

		while (magnitude >= Pow10(digits))
		{
			digits++;
		}

		return digits;
	}

	/// <summary>
	/// Counts how many trailing decimal zeros a value has, up to a known upper bound.
	/// </summary>
	/// <param name="value">The value to inspect. Must not be zero.</param>
	/// <param name="maxZeros">An upper bound on the number of trailing zeros.</param>
	/// <returns>The number of trailing decimal zeros.</returns>
	/// <remarks>
	/// Binary searches on divisibility so the cost is logarithmic in the digit count instead of
	/// linear, which matters for significands with many digits.
	/// </remarks>
	private static int CountTrailingZeros(BigInteger value, int maxZeros)
	{
		if (maxZeros <= 0 || !(value % Base10).IsZero)
		{
			return 0;
		}

		int low = 1;
		int high = maxZeros;
		while (low < high)
		{
			int middle = low + ((high - low + 1) / 2);
			if ((value % Pow10(middle)).IsZero)
			{
				low = middle;
			}
			else
			{
				high = middle - 1;
			}
		}

		return low;
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="PreciseNumber"/> struct.
	/// </summary>
	/// <param name="exponent">The exponent of the number.</param>
	/// <param name="significand">The significand of the number.</param>
	internal PreciseNumber(int exponent, BigInteger significand)
		: this(exponent, significand, true)
	{ }

	/// <summary>
	/// Initializes a new instance of the <see cref="PreciseNumber"/> struct.
	/// </summary>
	/// <param name="exponent">The exponent of the number.</param>
	/// <param name="significand">The significand of the number.</param>
	/// <param name="sanitize">If true, trailing zeros in the significand will be removed.</param>
	internal PreciseNumber(int exponent, BigInteger significand, bool sanitize)
	{
		if (significand.IsZero)
		{
			Exponent = sanitize ? 0 : exponent;
			Significand = BigInteger.Zero;
			SignificantDigits = 0;
			return;
		}

		int significantDigits = CountDigits(significand);

		if (sanitize)
		{
			// The leading digit is non-zero, so at most significantDigits - 1 zeros can trail.
			int trailingZeros = CountTrailingZeros(significand, significantDigits - 1);
			if (trailingZeros > 0)
			{
				significand /= Pow10(trailingZeros);
				exponent = checked(exponent + trailingZeros);
				significantDigits -= trailingZeros;
			}
		}

		SignificantDigits = significantDigits;
		Exponent = exponent;
		Significand = significand;
	}

	/// <summary>
	/// Gets the value -1 for the type.
	/// </summary>
	public static PreciseNumber NegativeOne { get; } = new(0, -1);

	/// <inheritdoc/>
	public static PreciseNumber One { get; } = new(0, 1);

	/// <inheritdoc/>
	public static PreciseNumber Zero { get; } = new(0, 0);

	/// <summary>
	/// The number of significant digits carried by <see cref="E"/>, <see cref="Pi"/>,
	/// <see cref="Tau"/>, <see cref="Ln2"/>, and <see cref="Ln10"/>.
	/// </summary>
	/// <remarks>
	/// Chosen to match the 150 digits <c>ktsu.Semantics</c> standardizes on for the conversion
	/// factors it derives from pi, so that the two libraries cannot disagree about pi. It is also
	/// well above <see cref="MinimumDivisionPrecision"/>, so an expression mixing a constant with a
	/// quotient is no longer capped at the constant's precision.
	/// <para>
	/// Argument reduction cannot be more accurate than the constant it reduces by: reducing an angle
	/// of magnitude 10^d modulo tau to n correct digits spends roughly d of the constant's digits
	/// before it starts on the answer. 150 leaves room for that.
	/// </para>
	/// </remarks>
	public const int ConstantPrecision = 150;

	private const int EExponent = -149;

	/// <summary>
	/// Gets the value of e for the type, correctly rounded to <see cref="ConstantPrecision"/>
	/// significant digits.
	/// </summary>
	/// <remarks>Its own literal, never computed from another constant, so that an error in one cannot reach the others.</remarks>
	public static PreciseNumber E { get; } = new(EExponent, BigInteger.Parse("271828182845904523536028747135266249775724709369995957496696762772407663035354759457138217852516642742746639193200305992181741359662904357290033429526", InvariantCulture));

	private const int PiExponent = -149;

	/// <summary>
	/// Gets the value of pi for the type, correctly rounded to <see cref="ConstantPrecision"/>
	/// significant digits.
	/// </summary>
	/// <remarks>Its own literal, never computed from another constant, so that an error in one cannot reach the others.</remarks>
	public static PreciseNumber Pi { get; } = new(PiExponent, BigInteger.Parse("314159265358979323846264338327950288419716939937510582097494459230781640628620899862803482534211706798214808651328230664709384460955058223172535940813", InvariantCulture));

	private const int TauExponent = -149;

	/// <summary>
	/// Gets the value of tau for the type, correctly rounded to <see cref="ConstantPrecision"/>
	/// significant digits.
	/// </summary>
	/// <remarks>
	/// Its own literal, never computed from another constant, so that an error in one cannot reach
	/// the others. It nonetheless agrees exactly with <see cref="Pi"/> doubled, which
	/// <c>TestTauIsExactlyPiDoubled</c> pins so that the two cannot drift apart.
	/// </remarks>
	public static PreciseNumber Tau { get; } = new(TauExponent, BigInteger.Parse("628318530717958647692528676655900576839433879875021164194988918461563281257241799725606965068423413596429617302656461329418768921910116446345071881626", InvariantCulture));

	private const int Ln2Exponent = -150;

	/// <summary>
	/// Gets the natural logarithm of two, correctly rounded to <see cref="ConstantPrecision"/>
	/// significant digits.
	/// </summary>
	/// <remarks>Its own literal, never computed from another constant, so that an error in one cannot reach the others.</remarks>
	public static PreciseNumber Ln2 { get; } = new(Ln2Exponent, BigInteger.Parse("693147180559945309417232121458176568075500134360255254120680009493393621969694715605863326996418687542001481020570685733685520235758130557032670751635", InvariantCulture));

	private const int Ln10Exponent = -149;

	/// <summary>
	/// Gets the natural logarithm of ten, correctly rounded to <see cref="ConstantPrecision"/>
	/// significant digits.
	/// </summary>
	/// <remarks>
	/// Its own literal, never computed from another constant, so that an error in one cannot reach
	/// the others. Its 150th significant digit is a zero, which the constructor removes along with
	/// any other trailing zero, so it stores 149 digits for the same value.
	/// </remarks>
	public static PreciseNumber Ln10 { get; } = new(Ln10Exponent, BigInteger.Parse("230258509299404568401799145468436420760110148862877297603332790096757260967735248023599720508959829834196778404228624863340952546508280675666628736910", InvariantCulture));

	/// <summary>
	/// Reduced forms of the constants above, keyed by the constant and the number of significant
	/// digits asked of it.
	/// </summary>
	/// <remarks>
	/// Multiplication is exact, so any product involving a <see cref="ConstantPrecision"/> digit
	/// constant carries at least that many digits. A caller that only wants fifteen pays for all of
	/// them unless it asks for fifteen, and asking repeatedly should not re-round every time.
	/// </remarks>
	private static readonly ConcurrentDictionary<(PreciseNumber Constant, int SignificantDigits), PreciseNumber> constantCache = new();

	/// <summary>
	/// Gets the value of e reduced to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>
	/// <see cref="E"/> rounded to <paramref name="significantDigits"/> significant digits, or
	/// <see cref="E"/> itself when that is no fewer digits than it carries.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	public static PreciseNumber ETo(int significantDigits) =>
		ConstantTo(E, significantDigits);

	/// <summary>
	/// Gets the value of pi reduced to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>
	/// <see cref="Pi"/> rounded to <paramref name="significantDigits"/> significant digits, or
	/// <see cref="Pi"/> itself when that is no fewer digits than it carries.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	public static PreciseNumber PiTo(int significantDigits) =>
		ConstantTo(Pi, significantDigits);

	/// <summary>
	/// Gets the value of tau reduced to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>
	/// <see cref="Tau"/> rounded to <paramref name="significantDigits"/> significant digits, or
	/// <see cref="Tau"/> itself when that is no fewer digits than it carries.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	public static PreciseNumber TauTo(int significantDigits) =>
		ConstantTo(Tau, significantDigits);

	/// <summary>
	/// Gets the natural logarithm of two reduced to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>
	/// <see cref="Ln2"/> rounded to <paramref name="significantDigits"/> significant digits, or
	/// <see cref="Ln2"/> itself when that is no fewer digits than it carries.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	public static PreciseNumber Ln2To(int significantDigits) =>
		ConstantTo(Ln2, significantDigits);

	/// <summary>
	/// Gets the natural logarithm of ten reduced to the specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>
	/// <see cref="Ln10"/> rounded to <paramref name="significantDigits"/> significant digits, or
	/// <see cref="Ln10"/> itself when that is no fewer digits than it carries.
	/// </returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	public static PreciseNumber Ln10To(int significantDigits) =>
		ConstantTo(Ln10, significantDigits);

	/// <summary>
	/// Reduces one of the constants to the specified number of significant digits, serving it from
	/// a cache.
	/// </summary>
	/// <param name="constant">The full precision constant.</param>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>The constant at the requested precision, rounded half away from zero.</returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	private static PreciseNumber ConstantTo(PreciseNumber constant, int significantDigits)
	{
		if (significantDigits < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(significantDigits), significantDigits, "At least one significant digit is required.");
		}

		return significantDigits >= constant.SignificantDigits
			? constant
			: constantCache.GetOrAdd(
				(constant, significantDigits),
				static key => key.Constant.ReduceSignificance(key.SignificantDigits));
	}

	/// <summary>
	/// Gets the exponent of the number.
	/// </summary>
	public int Exponent { get; }

	/// <summary>
	/// Gets the significand of the number.
	/// </summary>
	public BigInteger Significand { get; }

	/// <summary>
	/// Gets the number of significant digits in the number.
	/// </summary>
	public int SignificantDigits { get; }

	/// <summary>
	/// Gets the invariant culture information.
	/// </summary>
	internal static CultureInfo InvariantCulture { get; } = CultureInfo.InvariantCulture;

	private const int DecimalRadix = 10;

	/// <inheritdoc/>
	public static int Radix => DecimalRadix;

	/// <inheritdoc/>
	public static PreciseNumber AdditiveIdentity => Zero;

	/// <inheritdoc/>
	public static PreciseNumber MultiplicativeIdentity => One;

	/// <inheritdoc/>
	public bool Equals(PreciseNumber other) =>
		Equal(this, other);

	/// <inheritdoc/>
	/// <remarks>
	/// Hashes the sanitized form rather than the stored fields. <see cref="Equals(PreciseNumber)"/>
	/// compares numerically, so an un-sanitized 2.50 - significand 250 at exponent -2, reachable
	/// through <see cref="CreateFromComponents(int, BigInteger, bool)"/> and the commonizing
	/// helpers - equals a sanitized 2.5 and has to hash alike, or the two land in different buckets
	/// of a hash table and lookups silently miss.
	/// </remarks>
	public override int GetHashCode()
	{
		if (Significand.IsZero)
		{
			// Every zero is equal, whatever exponent it happens to be stored at.
			return HashCode.Combine(0, BigInteger.Zero);
		}

		// The leading digit is non-zero, so at most SignificantDigits - 1 zeros can trail.
		int trailingZeros = CountTrailingZeros(Significand, SignificantDigits - 1);

		// Unchecked because a hash must not throw. The sanitizing constructor does this addition
		// checked, so an exponent that could overflow here cannot survive ordinary arithmetic
		// anyway, and a wrapped value still hashes Equals-equal pairs to the same bucket.
		return trailingZeros == 0
			? HashCode.Combine(Exponent, Significand)
			: HashCode.Combine(unchecked(Exponent + trailingZeros), Significand / Pow10(trailingZeros));
	}

	/// <inheritdoc/>
	public override string ToString() => ToString(this, null, null);

	/// <inheritdoc/>
	public string ToString(IFormatProvider? formatProvider) => ToString(this, null, formatProvider);

	/// <inheritdoc/>
	public string ToString(string format) => ToString(this, format, null);

	/// <summary>
	/// Converts the current instance to its equivalent string representation using the specified format and format provider.
	/// </summary>
	/// <param name="number">The <see cref="PreciseNumber"/> number to convert.</param>
	/// <param name="format">A numeric format string.</param>
	/// <param name="formatProvider">An object that supplies culture-specific formatting information.</param>
	/// <returns>A string representation of the current instance.</returns>
	public static string ToString(PreciseNumber number, string? format, IFormatProvider? formatProvider)
	{
		NumberFormatInfo numberFormat = NumberFormatInfo.GetInstance(formatProvider ?? InvariantCulture);
		if (!IsPlainGeneralFormat(format))
		{
			return number.FormatStandard(format, numberFormat);
		}

		long desiredAlloc = number.GetFormattedLengthBound(numberFormat);

		char[]? rentedBuffer = desiredAlloc > MaxStackAllocChars ? ArrayPool<char>.Shared.Rent((int)desiredAlloc) : null;
		Span<char> stackBuffer = stackalloc char[MaxStackAllocChars];
		Span<char> buffer = rentedBuffer is null ? stackBuffer : rentedBuffer.AsSpan();

		try
		{
			return number.TryFormat(buffer, out int charsWritten, format.AsSpan(), formatProvider)
				? buffer[..charsWritten].ToString()
				: string.Empty;
		}
		finally
		{
			if (rentedBuffer is not null)
			{
				ArrayPool<char>.Shared.Return(rentedBuffer);
			}
		}
	}

	/// <inheritdoc/>
	public string ToString(string? format, IFormatProvider? formatProvider) => ToString(this, format, formatProvider);

	/// <summary>
	/// Returns an upper bound on the number of characters this number needs in fixed point notation.
	/// </summary>
	/// <param name="numberFormat">The format supplying the sign and decimal separator.</param>
	/// <returns>A length no shorter than the rendered text, and no longer than <see cref="Array.MaxLength"/>.</returns>
	/// <exception cref="OverflowException">Thrown when the text would be longer than any string can hold.</exception>
	/// <remarks>
	/// This is a property of the value, not of any destination, so <see cref="TryFormat"/> throws
	/// rather than returning <see langword="false"/>. Callers such as string interpolation and
	/// <see cref="System.Text.StringBuilder"/> read <see langword="false"/> as a request to grow the
	/// buffer and retry, which no buffer could ever satisfy.
	/// </remarks>
	private long GetFormattedLengthBound(NumberFormatInfo numberFormat)
	{
		if (Significand.IsZero)
		{
			return 1;
		}

		// Digits, plus the padding zeros implied by the exponent, plus the sign, the decimal
		// separator and a possible leading "0". Widened, because an exponent of int.MinValue has
		// no negation that fits an int and one near int.MaxValue would wrap the sum.
		long bound = SignificantDigits
			+ long.Abs(Exponent)
			+ numberFormat.NegativeSign.Length
			+ numberFormat.NumberDecimalSeparator.Length
			+ 1;

		if (bound > Array.MaxLength)
		{
			throw new OverflowException(
				$"An exponent of {Exponent.ToString(InvariantCulture)} needs more characters in fixed point notation than a string can hold.");
		}

		return bound;
	}

	/// <summary>
	/// Returns the absolute value of the current instance.
	/// </summary>
	/// <returns>The absolute value of the current instance.</returns>
	public PreciseNumber Abs() => Abs(this);

	/// <summary>
	/// Rounds the current instance to the specified number of decimal digits.
	/// </summary>
	/// <param name="decimalDigits">The number of decimal digits to round to.</param>
	/// <returns>A new instance of <see cref="PreciseNumber"/> rounded to the specified number of decimal digits.</returns>
	/// <remarks>
	/// Rounds half away from zero, so 1.235 becomes 1.24 and 1.2349 becomes 1.23. A negative
	/// <paramref name="decimalDigits"/> rounds to a place left of the units, so 1234 rounded to -2
	/// becomes 1200 and 1500 rounded to -3 becomes 2000.
	/// </remarks>
	public PreciseNumber Round(int decimalDigits) => Round(decimalDigits, MidpointRounding.AwayFromZero);

	/// <summary>
	/// Rounds to a decimal place using the specified rounding convention.
	/// </summary>
	/// <param name="decimalDigits">The decimal places to keep. Negative values round left of the units.</param>
	/// <param name="mode">How to round the discarded digits.</param>
	/// <returns>The rounded number.</returns>
	/// <exception cref="ArgumentOutOfRangeException">The rounding mode is not defined.</exception>
	public PreciseNumber Round(int decimalDigits, MidpointRounding mode)
	{
		if (mode is < MidpointRounding.ToEven or > MidpointRounding.ToPositiveInfinity)
		{
			throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown rounding mode.");
		}

		// The requested place, as the exponent of its digit. Anything stored below it is dropped.
		// Working from this rather than from CountDecimalDigits keeps the arithmetic right whatever
		// the sign of the stored exponent: a value with trailing zeros, stored with a positive
		// exponent, has its last digit that many places left of the units.
		long targetExponent = -(long)decimalDigits;
		if (Exponent < targetExponent)
		{
			// One extra digit is enough to put the whole significand below halfway. Directed
			// rounding can still produce one unit at the requested place, however far away it is.
			int droppedDigits = (int)long.Min(targetExponent - Exponent, SignificantDigits + 1);
			BigInteger newSignificand = DropDigits(Significand, droppedDigits, mode);
			int newExponent = newSignificand.IsZero ? 0 : checked((int)targetExponent);
			return new PreciseNumber(newExponent, newSignificand);
		}

		return this;
	}

	/// <summary>Rounds toward negative infinity.</summary>
	/// <param name="decimalDigits">The decimal places to keep. Defaults to whole numbers.</param>
	/// <returns>The greatest multiple of the requested unit no greater than this value.</returns>
	public PreciseNumber Floor(int decimalDigits = 0) => Round(decimalDigits, MidpointRounding.ToNegativeInfinity);

	/// <summary>Rounds toward positive infinity.</summary>
	/// <param name="decimalDigits">The decimal places to keep. Defaults to whole numbers.</param>
	/// <returns>The least multiple of the requested unit no less than this value.</returns>
	public PreciseNumber Ceiling(int decimalDigits = 0) => Round(decimalDigits, MidpointRounding.ToPositiveInfinity);

	/// <summary>Discards digits toward zero.</summary>
	/// <param name="decimalDigits">The decimal places to keep. Defaults to whole numbers.</param>
	/// <returns>The truncated number.</returns>
	public PreciseNumber Truncate(int decimalDigits = 0) => Round(decimalDigits, MidpointRounding.ToZero);

	/// <summary>
	/// Clamps the specified value between the minimum and maximum values.
	/// </summary>
	/// <typeparam name="TNumber">The type of the value to clamp.</typeparam>
	/// <param name="min">The minimum value.</param>
	/// <param name="max">The maximum value.</param>
	/// <returns>The clamped value.</returns>
	/// <exception cref="ArgumentException"><paramref name="min"/> is greater than <paramref name="max"/>.</exception>
	public PreciseNumber Clamp<TNumber>(TNumber min, TNumber max)
		where TNumber : INumber<TNumber>
	{
		PreciseNumber sigMin = min.ToPreciseNumber();
		PreciseNumber sigMax = max.ToPreciseNumber();
		if (sigMin > sigMax)
		{
			throw new ArgumentException($"'{sigMin}' cannot be greater than {sigMax}.", nameof(min));
		}

		PreciseNumber clampedToMax = this > sigMax ? sigMax : this;
		return this < sigMin ? sigMin : clampedToMax;
	}

	internal static PreciseNumber CreateFromComponents(int exponent, BigInteger significand) =>
		new(exponent, significand);

	internal static PreciseNumber CreateFromComponents(int exponent, BigInteger significand, bool sanitize) =>
		new(exponent, significand, sanitize);

	/// <summary>
	/// Creates a <see cref="PreciseNumber"/> from a floating point value.
	/// </summary>
	/// <typeparam name="TFloat">The type of the floating point value.</typeparam>
	/// <param name="input">The floating point value.</param>
	/// <returns>A <see cref="PreciseNumber"/> representing the floating point value.</returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the input is infinite or NaN.</exception>
	internal static PreciseNumber CreateFromFloatingPoint<TFloat>(TFloat input)
		where TFloat : INumber<TFloat>
	{
		if (TFloat.IsInfinity(input))
		{
			throw new ArgumentOutOfRangeException(nameof(input), "Infinite values are not supported");
		}
		else if (TFloat.IsNaN(input))
		{
			throw new ArgumentOutOfRangeException(nameof(input), "NaN values are not supported");
		}

		AssertDoesImplementGenericInterface(typeof(TFloat), typeof(IFloatingPoint<>));

		if (TFloat.IsZero(input))
		{
			return Zero;
		}
		else if (input == TFloat.One)
		{
			return One;
		}
		else if (input == -TFloat.One)
		{
			return NegativeOne;
		}

		return CreatePreciseNumberFromNonSpecialFloat(input);

	}

	private static PreciseNumber CreatePreciseNumberFromNonSpecialFloat<TFloat>(TFloat input)
		where TFloat : INumber<TFloat>
	{
		string format = GetStringFormatForFloatType<TFloat>();

		Span<char> rendered = stackalloc char[MaxStackAllocChars];
		return input.TryFormat(rendered, out int renderedLength, format.AsSpan(), InvariantCulture)
			? ParseRenderedFloat(rendered[..renderedLength])
			: ParseRenderedFloat(input.ToString(format, InvariantCulture).AsSpan());
	}

	/// <summary>
	/// Converts the round-trippable text of a floating point value into a <see cref="PreciseNumber"/>.
	/// </summary>
	/// <param name="text">The rendered value, optionally in scientific notation.</param>
	/// <returns>A <see cref="PreciseNumber"/> with the same value.</returns>
	private static PreciseNumber ParseRenderedFloat(ReadOnlySpan<char> text)
	{
		int exponentValue = 0;
		int exponentIndex = text.IndexOfAny('E', 'e');
		if (exponentIndex >= 0)
		{
			exponentValue = int.Parse(text[(exponentIndex + 1)..], NumberStyles.Integer, InvariantCulture);
			text = text[..exponentIndex];
		}

		bool isInteger = !text.Contains('.');

		while (text.Length > 2 && text[^1] == '0')
		{
			text = text[..^1];
			if (isInteger)
			{
				++exponentValue;
			}
		}

		int decimalIndex = text.IndexOf('.');
		ReadOnlySpan<char> integerComponent = decimalIndex < 0 ? text : text[..decimalIndex];
		ReadOnlySpan<char> fractionalComponent = decimalIndex < 0 ? "0".AsSpan() : text[(decimalIndex + 1)..];
		exponentValue -= fractionalComponent.Length;

		int digitLength = integerComponent.Length + fractionalComponent.Length;
		char[]? rentedDigits = digitLength > MaxStackAllocChars ? ArrayPool<char>.Shared.Rent(digitLength) : null;
		Span<char> stackDigits = stackalloc char[MaxStackAllocChars];
		Span<char> digits = rentedDigits is null ? stackDigits : rentedDigits.AsSpan();

		try
		{
			integerComponent.CopyTo(digits);
			fractionalComponent.CopyTo(digits[integerComponent.Length..]);

			return new(exponentValue, BigInteger.Parse(digits[..digitLength], NumberStyles.Integer, InvariantCulture));
		}
		finally
		{
			if (rentedDigits is not null)
			{
				ArrayPool<char>.Shared.Return(rentedDigits);
			}
		}
	}

	/// <summary>
	/// Gets the format that renders a floating point value as the shortest text that round-trips.
	/// </summary>
	/// <remarks>
	/// A fixed precision such as <c>E15</c> rounds values that need 17 digits, which turns
	/// <see cref="double.MaxValue"/> into a number that converts back to infinity.
	/// </remarks>
	internal static string GetStringFormatForFloatType<TFloat>()
		where TFloat : INumber<TFloat>
		=> "R";

	/// <summary>
	/// Creates a <see cref="PreciseNumber"/> from an integer value.
	/// </summary>
	/// <typeparam name="TInteger">The type of the integer value.</typeparam>
	/// <param name="input">The integer value.</param>
	/// <returns>A <see cref="PreciseNumber"/> representing the integer value.</returns>
	internal static PreciseNumber CreateFromInteger<TInteger>(TInteger input)
		where TInteger : INumber<TInteger>
	{
		AssertDoesImplementGenericInterface(typeof(TInteger), typeof(IBinaryInteger<>));

		bool isOne = input == TInteger.One;
		bool isNegativeOne = TInteger.IsNegative(input) && input == -TInteger.One;
		bool isZero = TInteger.IsZero(input);

		if (isZero)
		{
			return Zero;
		}

		if (isOne)
		{
			return One;
		}

		if (isNegativeOne)
		{
			return NegativeOne;
		}

		// The constructor sanitizes trailing zeros, so there is no need to do it again here.
		return new(0, BigInteger.CreateChecked(input));
	}

	/// <summary>
	/// Creates a repeating digit sequence of a specified length.
	/// </summary>
	/// <param name="digit">The digit to repeat.</param>
	/// <param name="numberOfRepeats">The number of times to repeat the digit.</param>
	/// <returns>A <see cref="BigInteger"/> representing the repeating digit sequence.</returns>
	internal static BigInteger CreateRepeatingDigits(int digit, int numberOfRepeats)
	{
		if (numberOfRepeats <= 0)
		{
			return 0;
		}

		// digit * (10^n - 1) / 9 is the repunit of length n scaled by the digit.
		return digit * (Pow10(numberOfRepeats) - BigInteger.One) / 9;
	}

	private static BigInteger DropDigitsRoundingHalfAwayFromZero(BigInteger significand, int droppedDigits) =>
		DropDigits(significand, droppedDigits, MidpointRounding.AwayFromZero);

	/// <summary>
	/// Removes the lowest digits of a significand and rounds using their exact value.
	/// </summary>
	/// <param name="significand">The significand to shorten.</param>
	/// <param name="droppedDigits">How many of the lowest digits to remove. Must be positive.</param>
	/// <param name="mode">How to round the discarded digits.</param>
	/// <returns>The rounded significand.</returns>
	private static BigInteger DropDigits(BigInteger significand, int droppedDigits, MidpointRounding mode)
	{
		BigInteger divisor = Pow10(droppedDigits);

		// DivRem truncates toward zero and gives the remainder the sign of the significand.
		BigInteger kept = BigInteger.DivRem(significand, divisor, out BigInteger dropped);
		bool adjust = mode switch
		{
			MidpointRounding.ToNegativeInfinity => dropped.Sign < 0,
			MidpointRounding.ToPositiveInfinity => dropped.Sign > 0,
			MidpointRounding.ToZero => false,
			MidpointRounding.ToEven when kept.IsEven => BigInteger.Abs(dropped) * 2 > divisor,
			_ => BigInteger.Abs(dropped) * 2 >= divisor,
		};

		return adjust ? kept + significand.Sign : kept;
	}

	/// <summary>
	/// Gets a value indicating whether the current instance is exactly one in canonical form.
	/// </summary>
	private bool IsUnit => Exponent == 0 && Significand.IsOne;

	/// <summary>
	/// Gets a value indicating whether the current instance has infinite precision.
	/// </summary>
	internal bool HasInfinitePrecision =>
		Exponent == 0
		&& (Significand == BigInteger.One || Significand == BigInteger.Zero || Significand == BigInteger.MinusOne);

	/// <summary>
	/// Gets the lower of the decimal digit counts of two numbers.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns>The lower of the decimal digit counts of the two numbers.</returns>
	internal static long LowestDecimalDigits(PreciseNumber left, PreciseNumber right)
	{
		long leftDecimalDigits = left.CountDecimalDigits();
		long rightDecimalDigits = right.CountDecimalDigits();

		leftDecimalDigits = left.HasInfinitePrecision ? rightDecimalDigits : leftDecimalDigits;
		rightDecimalDigits = right.HasInfinitePrecision ? leftDecimalDigits : rightDecimalDigits;

		return leftDecimalDigits < rightDecimalDigits
			? leftDecimalDigits
			: rightDecimalDigits;
	}

	/// <summary>
	/// Gets the lower of the significant digit counts of two numbers.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns>The lower of the significant digit counts of the two numbers.</returns>
	internal static int LowestSignificantDigits(PreciseNumber left, PreciseNumber right)
	{
		int leftSignificantDigits = left.SignificantDigits;
		int rightSignificantDigits = right.SignificantDigits;

		leftSignificantDigits = left.HasInfinitePrecision ? rightSignificantDigits : leftSignificantDigits;
		rightSignificantDigits = right.HasInfinitePrecision ? leftSignificantDigits : rightSignificantDigits;

		return leftSignificantDigits < rightSignificantDigits
		? leftSignificantDigits
		: rightSignificantDigits;
	}

	/// <summary>
	/// Counts the number of decimal digits in the current instance.
	/// </summary>
	/// <returns>The number of decimal digits in the current instance.</returns>
	/// <remarks>
	/// Widened, because an exponent of <see cref="int.MinValue"/> implies one more decimal digit
	/// than an <see cref="int"/> can count.
	/// </remarks>
	internal long CountDecimalDigits() =>
		Exponent > 0
		? 0
		: -(long)Exponent;

	/// <summary>
	/// Reduces the significance of the current instance to a specified number of significant digits.
	/// </summary>
	/// <param name="significantDigits">The number of significant digits to reduce to.</param>
	/// <returns>A new instance of <see cref="PreciseNumber"/> reduced to the specified number of significant digits.</returns>
	/// <remarks>Rounds half away from zero, so 123.5 becomes 124 and 123.456 becomes 123 at three digits.</remarks>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	/// <exception cref="OverflowException">Thrown when the result needs an exponent outside the range of an <see cref="int"/>.</exception>
	public PreciseNumber ReduceSignificance(int significantDigits)
	{
		if (significantDigits < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(significantDigits), significantDigits, "At least one significant digit is required.");
		}

		int significantDifference = significantDigits < SignificantDigits
			? SignificantDigits - significantDigits
			: 0;

		if (significantDifference == 0)
		{
			return this;
		}

		int newExponent = checked(Exponent + significantDifference);
		BigInteger newSignificand = DropDigitsRoundingHalfAwayFromZero(Significand, significantDifference);
		return new(newExponent, newSignificand);
	}

	/// <summary>
	/// Adjusts the exponents of two <see cref="PreciseNumber"/> instances to a common exponent.
	/// </summary>
	/// <param name="left">The left <see cref="PreciseNumber"/> instance.</param>
	/// <param name="right">The right <see cref="PreciseNumber"/> instance.</param>
	/// <returns>A tuple containing the commonized <see cref="PreciseNumber"/> instances.</returns>
	internal static (PreciseNumber, PreciseNumber) MakeCommonized(PreciseNumber left, PreciseNumber right)
	{
		(PreciseNumber commonLeft, PreciseNumber commonRight, int _) = MakeCommonizedWithExponent(left, right);
		return (commonLeft, commonRight);
	}

	/// <summary>
	/// Adjusts the exponents of two <see cref="PreciseNumber"/> instances to a common exponent and returns the common exponent.
	/// </summary>
	/// <param name="left">The left <see cref="PreciseNumber"/> instance.</param>
	/// <param name="right">The right <see cref="PreciseNumber"/> instance.</param>
	/// <returns>
	/// A tuple containing the commonized <see cref="PreciseNumber"/> instances and the common exponent.
	/// </returns>
	internal static (PreciseNumber, PreciseNumber, int) MakeCommonizedWithExponent(PreciseNumber left, PreciseNumber right)
	{
		int smallestExponent = left.Exponent < right.Exponent ? left.Exponent : right.Exponent;
		int exponentDifferenceLeft = Math.Abs(left.Exponent - smallestExponent);
		int exponentDifferenceRight = Math.Abs(right.Exponent - smallestExponent);
		BigInteger newSignificandLeft = left.Significand * BigInteger.Pow(Base10, exponentDifferenceLeft);
		BigInteger newSignificandRight = right.Significand * BigInteger.Pow(Base10, exponentDifferenceRight);

		return (new(smallestExponent, newSignificandLeft, sanitize: false),
			new(smallestExponent, newSignificandRight, sanitize: false),
			smallestExponent);
	}

	/// <summary>
	/// Scales the significands of two numbers to a common exponent without allocating
	/// intermediate <see cref="PreciseNumber"/> instances.
	/// </summary>
	/// <param name="left">The left number.</param>
	/// <param name="right">The right number.</param>
	/// <returns>The scaled significands and the exponent they share.</returns>
	/// <exception cref="OverflowException">Thrown when the exponents are further apart than the range of an <see cref="int"/>.</exception>
	private static (BigInteger Left, BigInteger Right, int Exponent) CommonizeSignificands(PreciseNumber left, PreciseNumber right)
	{
		int leftExponent = left.Exponent;
		int rightExponent = right.Exponent;

		if (leftExponent == rightExponent)
		{
			return (left.Significand, right.Significand, leftExponent);
		}

		// Exponents at opposite extremes are more than int.MaxValue apart, and an unchecked difference
		// would wrap negative and reach Pow10 as an unrelated ArgumentOutOfRangeException.
		return leftExponent > rightExponent
			? (left.Significand * Pow10(checked(leftExponent - rightExponent)), right.Significand, rightExponent)
			: (left.Significand, right.Significand * Pow10(checked(rightExponent - leftExponent)), leftExponent);
	}

	/// <summary>
	/// Orders two numbers, returning a negative value, zero, or a positive value.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns>A negative value if <paramref name="left"/> is smaller, zero if the two are equal, otherwise a positive value.</returns>
	/// <remarks>
	/// This is the single primitive behind every comparison operator. It short circuits on sign and
	/// on decimal magnitude so that significands only have to be scaled when the two numbers occupy
	/// the same decade.
	/// </remarks>
	private static int Compare(PreciseNumber left, PreciseNumber right)
	{
		int leftSign = left.Significand.Sign;
		int rightSign = right.Significand.Sign;

		if (leftSign != rightSign)
		{
			return leftSign < rightSign ? -1 : 1;
		}

		if (leftSign == 0)
		{
			return 0;
		}

		// A value lies in [10^(exponent + digits - 1), 10^(exponent + digits)), so a strictly larger
		// decimal magnitude always implies a strictly larger absolute value.
		long leftMagnitude = (long)left.Exponent + left.SignificantDigits;
		long rightMagnitude = (long)right.Exponent + right.SignificantDigits;

		if (leftMagnitude != rightMagnitude)
		{
			int magnitudeOrder = leftMagnitude < rightMagnitude ? -1 : 1;
			return leftSign < 0 ? -magnitudeOrder : magnitudeOrder;
		}

		(BigInteger commonLeft, BigInteger commonRight, _) = CommonizeSignificands(left, right);
		return BigInteger.Compare(commonLeft, commonRight);
	}

	/// <inheritdoc/>
	public int CompareTo(PreciseNumber other) =>
		Compare(this, other);

	/// <summary>
	/// Compares the current instance with another number of a specified type.
	/// </summary>
	/// <typeparam name="TNumber">The type of the number to compare with. Must implement <see cref="INumber{TNumber}"/>.</typeparam>
	/// <param name="obj">The number to compare with the current instance.</param>
	/// <returns>
	/// A value that indicates the relative order of the objects being compared.
	/// The return value has these meanings:
	/// <list type="table">
	/// <item>
	/// <term>Less than zero</term>
	/// <description>The current instance is less than <paramref name="obj"/>.</description>
	/// </item>
	/// <item>
	/// <term>Zero</term>
	/// <description>The current instance is equal to <paramref name="obj"/>.</description>
	/// </item>
	/// <item>
	/// <term>Greater than zero</term>
	/// <description>The current instance is greater than <paramref name="obj"/>.</description>
	/// </item>
	/// </list>
	/// </returns>
	/// <remarks>Every value is greater than <see langword="null"/>.</remarks>
	public int CompareTo<TNumber>(INumber<TNumber>? obj)
		where TNumber : INumber<TNumber>
	{
		if (obj is null)
		{
			return 1;
		}

		PreciseNumber other = ((TNumber)obj).ToPreciseNumber();
		return CompareTo(other);
	}

	/// <summary>
	/// Compares the current instance with an object.
	/// </summary>
	/// <param name="obj">The object to compare with, which must be a <see cref="PreciseNumber"/> or <see langword="null"/>.</param>
	/// <returns>
	/// A negative value, zero, or a positive value as the current instance is less than, equal to, or greater
	/// than <paramref name="obj"/>. Every value is greater than <see langword="null"/>.
	/// </returns>
	/// <exception cref="NotSupportedException"><paramref name="obj"/> is not a <see cref="PreciseNumber"/>.</exception>
	public int CompareTo(object? obj) =>
		obj switch
		{
			null => 1,
			PreciseNumber preciseNumber => Compare(this, preciseNumber),
			_ => throw new NotSupportedException(),
		};

	/// <summary>
	/// Compares the current instance with another number.
	/// </summary>
	/// <typeparam name="TInput">The type of the other number.</typeparam>
	/// <param name="other">The number to compare with the current instance.</param>
	/// <returns>A value indicating whether the current instance is less than, equal to, or greater than the other number.</returns>
	public int CompareTo<TInput>(TInput other)
		where TInput : INumber<TInput>
	{
		if (other is null)
		{
			return 1;
		}

		return Compare(this, other.ToPreciseNumber());
	}

	/// <inheritdoc/>
	public static PreciseNumber Abs(PreciseNumber value) =>
		value.Significand.Sign < 0 ? -value : value;

	/// <inheritdoc/>
	public static bool IsCanonical(PreciseNumber value) => true;

	/// <inheritdoc/>
	public static bool IsComplexNumber(PreciseNumber value) => !IsRealNumber(value);

	/// <inheritdoc/>
	/// <remarks>
	/// Trailing zeros are stored in <see cref="Exponent"/>, so 10 is significand 1 at exponent 1. The
	/// significand's parity is the value's only at exponent 0; any positive exponent makes the value a
	/// multiple of 10, and so even.
	/// </remarks>
	public static bool IsEvenInteger(PreciseNumber value) =>
		IsInteger(value) && (value.Exponent > 0 || value.Significand.IsEven);

	/// <inheritdoc/>
	public static bool IsFinite(PreciseNumber value) => true;

	/// <inheritdoc/>
	public static bool IsImaginaryNumber(PreciseNumber value) => !IsRealNumber(value);

	/// <inheritdoc/>
	public static bool IsInfinity(PreciseNumber value) => !IsFinite(value);

	/// <inheritdoc/>
	public static bool IsInteger(PreciseNumber value) =>
		value.Exponent >= 0;

	/// <inheritdoc/>
	public static bool IsNaN(PreciseNumber value) => false;

	/// <inheritdoc/>
	public static bool IsNegative(PreciseNumber value) => !IsPositive(value);

	/// <inheritdoc/>
	public static bool IsNegativeInfinity(PreciseNumber value) => IsInfinity(value) && IsNegative(value);

	/// <summary>
	/// Determines whether the specified value is normal.
	/// </summary>
	/// <param name="value">The PreciseNumber.</param>
	/// <returns><c>true</c> if the specified value is non-zero; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// Zero is not normal, as for <see cref="int"/>, <see cref="decimal"/> and <see cref="BigInteger"/>,
	/// so generic math that guards a division or a logarithm with <c>IsNormal</c> treats it the same way.
	/// </remarks>
	public static bool IsNormal(PreciseNumber value) => !value.Significand.IsZero;

	/// <inheritdoc/>
	/// <remarks>
	/// Only a value at exponent 0 can be odd, for the reason given on <see cref="IsEvenInteger"/>.
	/// </remarks>
	public static bool IsOddInteger(PreciseNumber value) =>
		IsInteger(value) && value.Exponent == 0 && !value.Significand.IsEven;

	/// <inheritdoc/>
	public static bool IsPositive(PreciseNumber value) =>
		value.Significand >= 0;

	/// <inheritdoc/>
	public static bool IsPositiveInfinity(PreciseNumber value) => IsInfinity(value) && IsPositive(value);

	/// <inheritdoc/>
	public static bool IsRealNumber(PreciseNumber value) => true;

	/// <inheritdoc/>
	/// <remarks>
	/// Always <c>false</c>: the exponent carries the magnitude, so no value loses digits near zero.
	/// </remarks>
	public static bool IsSubnormal(PreciseNumber value) => false;

	/// <inheritdoc/>
	public static bool IsZero(PreciseNumber value) =>
		value.Significand == 0;

	/// <inheritdoc/>
	/// <remarks>
	/// When the magnitudes are equal, the positive value is returned, as for <see cref="int"/> and <see cref="double"/>.
	/// </remarks>
	public static PreciseNumber MaxMagnitude(PreciseNumber x, PreciseNumber y)
	{
		int comparison = x.Abs().CompareTo(y.Abs());
		if (comparison != 0)
		{
			return comparison > 0 ? x : y;
		}

		return IsNegative(x) ? y : x;
	}

	/// <inheritdoc/>
	public static PreciseNumber MaxMagnitudeNumber(PreciseNumber x, PreciseNumber y) => MaxMagnitude(x, y);

	/// <inheritdoc/>
	/// <remarks>
	/// When the magnitudes are equal, the negative value is returned, as for <see cref="int"/> and <see cref="double"/>.
	/// </remarks>
	public static PreciseNumber MinMagnitude(PreciseNumber x, PreciseNumber y)
	{
		int comparison = x.Abs().CompareTo(y.Abs());
		if (comparison != 0)
		{
			return comparison < 0 ? x : y;
		}

		return IsNegative(x) ? x : y;
	}

	/// <inheritdoc/>
	public static PreciseNumber MinMagnitudeNumber(PreciseNumber x, PreciseNumber y) => MinMagnitude(x, y);

	/// <inheritdoc/>
	public static PreciseNumber Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider)
	{
		// Read the separator and signs from the same culture TryFormat writes them with, so that
		// Parse(x.ToString(p), p) round-trips for every provider.
		NumberFormatInfo numberFormat = NumberFormatInfo.GetInstance(provider ?? InvariantCulture);

		// Hex and binary input would be read as decimal digits and come back as the wrong number,
		// so refuse those styles outright, as decimal and double do.
		if ((style & UnsupportedParseStyles) != 0)
		{
			throw new ArgumentException(UnsupportedParseStylesMessage, nameof(style));
		}

		s = TrimTrailingNuls(s);
		s = TrimAllowedWhite(s, style);

		if (s.IsEmpty)
		{
			throw new FormatException(InvalidFormatMessage);
		}

		s = StripAffixes(s, style, numberFormat, out bool isNegative, out bool hasLeadingCurrencySymbol);

		if (s.Length == 1 && s[0] == '0')
		{
			return Zero;
		}

		(string decimalSeparator, string groupSeparator, string numberDecimalSeparator, string numberGroupSeparator) =
			ChooseSeparators(style, numberFormat, hasLeadingCurrencySymbol);
		bool allowThousands = style.HasFlag(NumberStyles.AllowThousands);
		bool allowDecimalPoint = style.HasFlag(NumberStyles.AllowDecimalPoint);
		bool allowExponent = style.HasFlag(NumberStyles.AllowExponent);

		// Collect the digits first and hand them to BigInteger in one go. Accumulating with
		// significand = significand * 10 + digit costs a full BigInteger multiply per character.
		char[]? rentedDigits = s.Length > MaxStackAllocChars ? ArrayPool<char>.Shared.Rent(s.Length) : null;
		Span<char> stackDigits = stackalloc char[MaxStackAllocChars];
		Span<char> digits = rentedDigits is null ? stackDigits : rentedDigits.AsSpan();

		try
		{
			int digitCount = 0;
			bool hasDecimal = false;
			int decimalDigits = 0;
			ReadOnlySpan<char> exponentText = [];
			bool hasExponent = false;

			for (int i = 0; i < s.Length; i++)
			{
				char c = s[i];
				int decimalLength = allowDecimalPoint ? MatchSeparator(s[i..], decimalSeparator, numberDecimalSeparator) : 0;
				if (decimalLength > 0)
				{
					if (hasDecimal)
					{
						throw new FormatException(InvalidFormatMessage);
					}

					hasDecimal = true;
					i += decimalLength - 1;
					continue;
				}

				// Group separators may only sit between integral digits.
				int groupLength = allowThousands && !hasDecimal && digitCount > 0 ? MatchSeparator(s[i..], groupSeparator, numberGroupSeparator) : 0;
				if (groupLength > 0)
				{
					i += groupLength - 1;
					continue;
				}

				if (allowExponent && c is 'e' or 'E')
				{
					exponentText = s[(i + 1)..];
					hasExponent = true;
					break;
				}

				if (c is < '0' or > '9')
				{
					throw new FormatException(InvalidFormatMessage);
				}

				if (hasDecimal)
				{
					decimalDigits++;
				}

				digits[digitCount++] = c;
			}

			if (digitCount == 0)
			{
				throw new FormatException(InvalidFormatMessage);
			}

			return FromParsedParts(digits[..digitCount], decimalDigits, hasExponent, exponentText, isNegative, numberFormat);
		}
		finally
		{
			if (rentedDigits is not null)
			{
				ArrayPool<char>.Shared.Return(rentedDigits);
			}
		}
	}

	/// <summary>
	/// Chooses the separators <see cref="Parse(ReadOnlySpan{char}, NumberStyles, IFormatProvider?)"/> reads
	/// between digits: a decimal and a group separator tried first, and a second pair tried after them,
	/// empty when there is none.
	/// </summary>
	/// <remarks>
	/// As in the BCL, a style that allows a currency symbol reads the culture's currency separators
	/// first, and also accepts its number separators unless a symbol was read ahead of the digits.
	/// Cultures such as fr-CH and en-DE separate money differently from other numbers, so <c>"1.5"</c>
	/// is one and a half there under <see cref="NumberStyles.Any"/>, not fifteen.
	/// </remarks>
	private static (string Decimal, string Group, string NumberDecimal, string NumberGroup) ChooseSeparators(NumberStyles style, NumberFormatInfo numberFormat, bool hasLeadingCurrencySymbol)
	{
		if (!style.HasFlag(NumberStyles.AllowCurrencySymbol))
		{
			return (numberFormat.NumberDecimalSeparator, numberFormat.NumberGroupSeparator, string.Empty, string.Empty);
		}

		return hasLeadingCurrencySymbol
			? (numberFormat.CurrencyDecimalSeparator, numberFormat.CurrencyGroupSeparator, string.Empty, string.Empty)
			: (numberFormat.CurrencyDecimalSeparator, numberFormat.CurrencyGroupSeparator, numberFormat.NumberDecimalSeparator, numberFormat.NumberGroupSeparator);
	}

	/// <summary>
	/// Returns the length of whichever of <paramref name="separator"/> and <paramref name="alternative"/>
	/// <paramref name="s"/> starts with, trying <paramref name="separator"/> first, or zero when it starts
	/// with neither. An empty separator never matches.
	/// </summary>
	private static int MatchSeparator(ReadOnlySpan<char> s, ReadOnlySpan<char> separator, ReadOnlySpan<char> alternative)
	{
		if (!separator.IsEmpty && StartsWithSeparator(s, separator))
		{
			return separator.Length;
		}

		return !alternative.IsEmpty && StartsWithSeparator(s, alternative) ? alternative.Length : 0;
	}

	/// <summary>
	/// Determines whether <paramref name="s"/> starts with <paramref name="separator"/>, letting a U+0020
	/// space in <paramref name="s"/> stand in for a U+00A0 or U+202F no-break space in the separator.
	/// </summary>
	/// <remarks>
	/// Cultures such as fr-FR, ru-RU and sv-SE group digits with a no-break space, but a keyboard types
	/// an ordinary one. The BCL numeric parsers accept it in their place, so <c>decimal.Parse("1 234,5", fr)</c>
	/// succeeds, and this matches them. Every other character is compared ordinally.
	/// </remarks>
	private static bool StartsWithSeparator(ReadOnlySpan<char> s, ReadOnlySpan<char> separator)
	{
		if (s.Length < separator.Length)
		{
			return false;
		}

		for (int i = 0; i < separator.Length; i++)
		{
			if (s[i] != separator[i] && !(s[i] == ' ' && separator[i] is '\u00A0' or '\u202F'))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Builds the value <see cref="Parse(ReadOnlySpan{char}, NumberStyles, IFormatProvider?)"/> read: the
	/// written <paramref name="digits"/>, of which the last <paramref name="decimalDigits"/> follow the
	/// decimal separator, scaled by <paramref name="exponentText"/> when <paramref name="hasExponent"/> is set.
	/// </summary>
	private static PreciseNumber FromParsedParts(ReadOnlySpan<char> digits, int decimalDigits, bool hasExponent, ReadOnlySpan<char> exponentText, bool isNegative, NumberFormatInfo numberFormat)
	{
		// Drop trailing zeros before applying the exponent, so that padding such as the zeros in
		// "2.500E-2147483647" can't push the arithmetic past int when the value itself fits.
		int significantDigitCount = digits.Length;
		while (significantDigitCount > 0 && digits[significantDigitCount - 1] == '0')
		{
			significantDigitCount--;
		}

		bool isZero = significantDigitCount == 0;
		long exponent = 0;
		if (hasExponent)
		{
			// long.Parse ignores trailing NULs by itself, so a NUL the parse kept because something follows
			// it, as in "3e1\0 " once the white space is trimmed, would otherwise slip through here.
			if (exponentText.Contains('\0'))
			{
				throw new FormatException(InvalidFormatMessage);
			}

			// Only a sign may precede its digits: NumberStyles.Integer would also let white space through,
			// accepting "1e 5" where every BCL numeric type rejects it. A zero is zero whatever its written
			// exponent, as for decimal and double, so only a nonzero value can overflow here.
			try
			{
				exponent = long.Parse(exponentText, NumberStyles.AllowLeadingSign, numberFormat);
			}
			catch (OverflowException) when (isZero)
			{
				return Zero;
			}
		}

		if (isZero)
		{
			return Zero;
		}

		// An exponent outside the range of int throws OverflowException, which TryParse reports as failure.
		exponent = checked(exponent - decimalDigits + (digits.Length - significantDigitCount));
		if (exponent is < int.MinValue or > int.MaxValue)
		{
			throw new OverflowException("Value was either too large or too small for a PreciseNumber.");
		}

		BigInteger significand = BigInteger.Parse(digits[..significantDigitCount], NumberStyles.None, InvariantCulture);

		if (isNegative)
		{
			significand = -significand;
		}

		return new((int)exponent, significand);
	}

	/// <summary>
	/// The white space that <see cref="NumberStyles.AllowLeadingWhite"/> and <see cref="NumberStyles.AllowTrailingWhite"/>
	/// permit: U+0009 to U+000D and U+0020, as for the BCL numeric types. Other Unicode white space, such as a no-break
	/// space or NEL, is not trimmed.
	/// </summary>
	private const string AllowedWhite = " \t\n\v\f\r";

	/// <summary>
	/// Removes the run of <c>'\0'</c> characters that ends <paramref name="s"/>, as the BCL parsers
	/// ignore it, so that text from a NUL-padded buffer parses the way <see cref="decimal"/> reads it.
	/// </summary>
	/// <remarks>
	/// Under every style, white space included: the NULs are dropped only when they are the very last
	/// characters, and only when something else comes before them, so text that is nothing but NULs
	/// is still an error.
	/// </remarks>
	private static ReadOnlySpan<char> TrimTrailingNuls(ReadOnlySpan<char> s)
	{
		ReadOnlySpan<char> trimmed = s.TrimEnd('\0');
		return trimmed.IsEmpty ? s : trimmed;
	}

	/// <summary>Trims the leading and trailing white space that <paramref name="style"/> allows.</summary>
	private static ReadOnlySpan<char> TrimAllowedWhite(ReadOnlySpan<char> s, NumberStyles style)
	{
		if (style.HasFlag(NumberStyles.AllowLeadingWhite))
		{
			s = s.TrimStart(AllowedWhite.AsSpan());
		}

		if (style.HasFlag(NumberStyles.AllowTrailingWhite))
		{
			s = s.TrimEnd(AllowedWhite.AsSpan());
		}

		return s;
	}

	/// <summary>
	/// Removes what <paramref name="style"/> allows around the digits: enclosing parentheses, a leading
	/// or trailing sign, and a leading or trailing currency symbol, returning the digits that remain.
	/// </summary>
	/// <remarks>
	/// Mirrors the BCL parsers. Parentheses mean negative and may not be combined with a sign. The sign
	/// and the currency symbol may come in either order on either side, as <c>-$1.5</c>, <c>$-1.5</c>
	/// and <c>1,5 €-</c> do. At most one sign and one symbol are read. White space may separate them
	/// from each other and from the digits as the BCL allows it: on the trailing side wherever
	/// <see cref="NumberStyles.AllowTrailingWhite"/> is set, as <c>1,234.50 -</c> (negative pattern 4)
	/// needs, and on the leading side under <see cref="NumberStyles.AllowLeadingWhite"/> after a currency
	/// symbol, after a sign once a currency symbol has been read, after an opening parenthesis that a
	/// currency symbol comes before, <c>$( 1,234.50)</c>, and after either when the format's
	/// <see cref="NumberFormatInfo.NumberNegativePattern"/> is 2, <c>- 1,234.50</c>.
	/// A no-break space next to a currency symbol is accepted under any style.
	/// </remarks>
	/// <exception cref="FormatException">Thrown when the parentheses enclose a sign.</exception>
	private static ReadOnlySpan<char> StripAffixes(ReadOnlySpan<char> s, NumberStyles style, NumberFormatInfo numberFormat, out bool isNegative, out bool hasLeadingCurrencySymbol)
	{
		ReadOnlySpan<char> currencySymbol = style.HasFlag(NumberStyles.AllowCurrencySymbol) ? numberFormat.CurrencySymbol : [];
		bool hasCurrencySymbol = false;
		bool hasOuterLeadingCurrencySymbol = false;

		bool allowParentheses = style.HasFlag(NumberStyles.AllowParentheses);
		if (allowParentheses)
		{
			StripCurrencySymbolOutsideParentheses(ref s, style, currencySymbol, ref hasCurrencySymbol, ref hasOuterLeadingCurrencySymbol);
		}

		bool hasParentheses = allowParentheses && IsEnclosedInParentheses(s);
		if (hasParentheses)
		{
			s = s[1..^1];

			// The opening parenthesis counts as a sign for the white space after it, as in the BCL: white space
			// may follow it when a currency symbol comes before it, or when the format writes "- n". A symbol
			// after the closing parenthesis does not count, as "( 5)$" is rejected by decimal too.
			if (style.HasFlag(NumberStyles.AllowLeadingWhite) && (hasOuterLeadingCurrencySymbol || numberFormat.NumberNegativePattern == 2))
			{
				s = s.TrimStart(AllowedWhite.AsSpan());
			}

			if (style.HasFlag(NumberStyles.AllowTrailingWhite))
			{
				s = s.TrimEnd(AllowedWhite.AsSpan());
			}
		}

		bool hasSign = false;
		isNegative = false;
		bool hadCurrencySymbol = hasCurrencySymbol;

		StripLeadingAffixes(ref s, style, numberFormat, currencySymbol, ref hasSign, ref isNegative, ref hasCurrencySymbol);
		hasLeadingCurrencySymbol = hasOuterLeadingCurrencySymbol || (hasCurrencySymbol && !hadCurrencySymbol);
		StripTrailingAffixes(ref s, style, numberFormat, currencySymbol, ref hasSign, ref isNegative, ref hasCurrencySymbol);

		if (hasParentheses)
		{
			if (hasSign)
			{
				throw new FormatException(InvalidFormatMessage);
			}

			isNegative = true;
		}

		return s;
	}

	/// <summary>
	/// Removes a currency symbol written outside the parentheses, as in <c>$(45)</c>, <c>$ (45)</c> and
	/// <c>(45)$</c>, for <see cref="StripAffixes"/>, along with the spaces it may have beside it.
	/// </summary>
	/// <remarks>
	/// The BCL takes the symbol either inside or outside the parentheses. It is removed only when what
	/// is left is wholly enclosed in them, and it counts as the one symbol a number may have, so
	/// <c>$($45)</c> and <c>$(45)$</c> still fail.
	/// </remarks>
	private static void StripCurrencySymbolOutsideParentheses(ref ReadOnlySpan<char> s, NumberStyles style, ReadOnlySpan<char> currencySymbol, ref bool hasCurrencySymbol, ref bool isLeading)
	{
		if (currencySymbol.IsEmpty)
		{
			return;
		}

		if (s.StartsWith(currencySymbol, StringComparison.Ordinal))
		{
			ReadOnlySpan<char> rest = s[currencySymbol.Length..].TrimStart(SpacesBesideCurrencySymbol(style.HasFlag(NumberStyles.AllowLeadingWhite)));
			if (IsEnclosedInParentheses(rest))
			{
				hasCurrencySymbol = true;
				isLeading = true;
				s = rest;
				return;
			}
		}

		if (s.EndsWith(currencySymbol, StringComparison.Ordinal))
		{
			ReadOnlySpan<char> rest = s[..^currencySymbol.Length].TrimEnd(SpacesBesideCurrencySymbol(style.HasFlag(NumberStyles.AllowTrailingWhite)));
			if (IsEnclosedInParentheses(rest))
			{
				hasCurrencySymbol = true;
				s = rest;
			}
		}
	}

	private static bool IsEnclosedInParentheses(ReadOnlySpan<char> s) => s.Length >= 2 && s[0] == '(' && s[^1] == ')';

	/// <summary>
	/// Removes a leading sign and a leading currency symbol, in either order, for <see cref="StripAffixes"/>.
	/// </summary>
	private static void StripLeadingAffixes(ref ReadOnlySpan<char> s, NumberStyles style, NumberFormatInfo numberFormat, ReadOnlySpan<char> currencySymbol, ref bool hasSign, ref bool isNegative, ref bool hasCurrencySymbol)
	{
		bool allowLeadingWhite = style.HasFlag(NumberStyles.AllowLeadingWhite);
		for (int pass = 0; pass < 2 && !s.IsEmpty; pass++)
		{
			bool leadingNegative = false;
			int signLength = hasSign ? 0 : ReadLeadingSign(s, style, numberFormat, out leadingNegative);
			if (signLength > 0)
			{
				hasSign = true;
				isNegative = leadingNegative;
				s = TrimWhiteAfterLeadingSign(s[signLength..], allowLeadingWhite, numberFormat, hasCurrencySymbol);
			}
			else if (!hasCurrencySymbol && !currencySymbol.IsEmpty && s.StartsWith(currencySymbol, StringComparison.Ordinal))
			{
				hasCurrencySymbol = true;
				s = s[currencySymbol.Length..].TrimStart(SpacesBesideCurrencySymbol(allowLeadingWhite));
			}
			else
			{
				break;
			}
		}
	}

	/// <summary>
	/// Trims the white space after a leading sign that the BCL takes: only under
	/// <see cref="NumberStyles.AllowLeadingWhite"/>, and only once a currency symbol has been read or when the
	/// format writes its negative numbers as <c>- n</c>.
	/// </summary>
	private static ReadOnlySpan<char> TrimWhiteAfterLeadingSign(ReadOnlySpan<char> s, bool allowLeadingWhite, NumberFormatInfo numberFormat, bool hasCurrencySymbol) =>
		allowLeadingWhite && (hasCurrencySymbol || numberFormat.NumberNegativePattern == 2)
			? s.TrimStart(AllowedWhite.AsSpan())
			: s;

	/// <summary>
	/// The characters trimmed beside a currency symbol: its rendered spaces, and white space too when the style allows it on that side.
	/// </summary>
	private static ReadOnlySpan<char> SpacesBesideCurrencySymbol(bool allowWhite) =>
		(allowWhite ? CurrencySymbolSpacesAndWhite : CurrencySymbolSpaces).AsSpan();

	/// <summary>
	/// Removes a trailing currency symbol and a trailing sign, in either order, for <see cref="StripAffixes"/>.
	/// </summary>
	private static void StripTrailingAffixes(ref ReadOnlySpan<char> s, NumberStyles style, NumberFormatInfo numberFormat, ReadOnlySpan<char> currencySymbol, ref bool hasSign, ref bool isNegative, ref bool hasCurrencySymbol)
	{
		bool allowTrailingSign = style.HasFlag(NumberStyles.AllowTrailingSign);
		bool allowTrailingWhite = style.HasFlag(NumberStyles.AllowTrailingWhite);
		for (int pass = 0; pass < 2 && !s.IsEmpty; pass++)
		{
			if (!hasCurrencySymbol && !currencySymbol.IsEmpty && s.EndsWith(currencySymbol, StringComparison.Ordinal))
			{
				hasCurrencySymbol = true;
				s = s[..^currencySymbol.Length].TrimEnd(SpacesBesideCurrencySymbol(allowTrailingWhite));
				continue;
			}

			bool trailingNegative = false;
			int signLength = hasSign || !allowTrailingSign ? 0 : ReadTrailingSign(s, numberFormat, out trailingNegative);
			if (signLength == 0)
			{
				break;
			}

			hasSign = true;
			isNegative = trailingNegative;
			s = s[..^signLength];

			// The BCL takes white space anywhere among the trailing affixes under AllowTrailingWhite
			if (allowTrailingWhite)
			{
				s = s.TrimEnd(AllowedWhite.AsSpan());
			}
		}
	}

	/// <summary>
	/// Reads a trailing sign spelled as <paramref name="numberFormat"/> spells it, or the ASCII hyphen,
	/// returning its length, or zero when <paramref name="s"/> does not end with one.
	/// </summary>
	private static int ReadTrailingSign(ReadOnlySpan<char> s, NumberFormatInfo numberFormat, out bool isNegative)
	{
		isNegative = true;
		if (!string.IsNullOrEmpty(numberFormat.NegativeSign) && s.EndsWith(numberFormat.NegativeSign, StringComparison.Ordinal))
		{
			return numberFormat.NegativeSign.Length;
		}

		if (s[^1] == '-')
		{
			return 1;
		}

		isNegative = false;
		return !string.IsNullOrEmpty(numberFormat.PositiveSign) && s.EndsWith(numberFormat.PositiveSign, StringComparison.Ordinal)
			? numberFormat.PositiveSign.Length
			: 0;
	}

	/// <summary>
	/// Reads a leading sign spelled as <paramref name="numberFormat"/> spells it, returning the index
	/// of the first character after it. The ASCII hyphen stays accepted whatever the culture spells
	/// its negative sign with, as it always has been here and as the BCL does for cultures that use
	/// U+2212. Neither sign is read unless <paramref name="style"/> allows a leading sign, so under
	/// <see cref="NumberStyles.None"/> a sign is left in place and rejected as a non-digit.
	/// </summary>
	private static int ReadLeadingSign(ReadOnlySpan<char> s, NumberStyles style, NumberFormatInfo numberFormat, out bool isNegative)
	{
		isNegative = false;
		if (!style.HasFlag(NumberStyles.AllowLeadingSign))
		{
			return 0;
		}

		isNegative = true;
		if (s.StartsWith(numberFormat.NegativeSign, StringComparison.Ordinal))
		{
			return numberFormat.NegativeSign.Length;
		}

		if (s[0] == '-')
		{
			return 1;
		}

		isNegative = false;
		return s.StartsWith(numberFormat.PositiveSign, StringComparison.Ordinal)
			? numberFormat.PositiveSign.Length
			: 0;
	}

	/// <inheritdoc/>
	public static PreciseNumber Parse(string s, NumberStyles style, IFormatProvider? provider) =>
		Parse(s.AsSpan(), style, provider);

	/// <inheritdoc/>
	public static PreciseNumber Parse(string s, IFormatProvider? provider) =>
		Parse(s, NumberStyles.Any, provider);

	/// <inheritdoc/>
	public static PreciseNumber Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
		Parse(s, NumberStyles.Any, provider);

	/// <inheritdoc/>
	public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out PreciseNumber result)
	{
		try
		{
			result = Parse(s, style, provider);
			return true;
		}
		catch (Exception ex) when (ex is FormatException or OverflowException)
		{
			result = default;
			return false;
		}
	}

	/// <inheritdoc/>
	public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out PreciseNumber result) =>
		TryParse(s.AsSpan(), style, provider, out result);

	/// <inheritdoc/>
	public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out PreciseNumber result) =>
		TryParse(s.AsSpan(), NumberStyles.Any, provider, out result);

	/// <inheritdoc/>
	public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PreciseNumber result) =>
		TryParse(s, NumberStyles.Any, provider, out result);

	/// <inheritdoc/>
	/// <exception cref="FormatException">Thrown when <paramref name="format"/> is not one of the standard formats G, R, F, N and E, optionally followed by a precision.</exception>
	/// <exception cref="OverflowException">Thrown when the text would be longer than any string can hold, whatever the size of <paramref name="destination"/>.</exception>
	public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
	{
		NumberFormatInfo numberFormat = NumberFormatInfo.GetInstance(provider ?? InvariantCulture);
		if (!IsPlainGeneralFormat(format))
		{
			string text = FormatStandard(format, numberFormat);
			if (!text.TryCopyTo(destination))
			{
				charsWritten = 0;
				return false;
			}

			charsWritten = text.Length;
			return true;
		}

		// Throws for text no string could hold, so that callers which grow their buffer on false
		// fail promptly instead of retrying without end.
		_ = GetFormattedLengthBound(numberFormat);

		if (Significand.IsZero)
		{
			charsWritten = 0;
			if (destination.IsEmpty)
			{
				return false;
			}

			destination[0] = '0';
			charsWritten = 1;
			return true;
		}

		int digitCount = SignificantDigits;
		char[]? rentedDigits = digitCount > MaxStackAllocChars ? ArrayPool<char>.Shared.Rent(digitCount) : null;
		Span<char> stackDigits = stackalloc char[MaxStackAllocChars];
		Span<char> digitBuffer = rentedDigits is null ? stackDigits : rentedDigits.AsSpan();

		try
		{
			if (!BigInteger.Abs(Significand).TryFormat(digitBuffer, out int digitsWritten, default, InvariantCulture))
			{
				charsWritten = 0;
				return false;
			}

			return TryWriteDigits(destination, digitBuffer[..digitsWritten], numberFormat, out charsWritten);
		}
		finally
		{
			if (rentedDigits is not null)
			{
				ArrayPool<char>.Shared.Return(rentedDigits);
			}
		}
	}

	/// <summary>
	/// Places the already rendered significand digits into <paramref name="destination"/>, inserting the
	/// sign, padding zeros and decimal separator required by this number's exponent.
	/// </summary>
	private bool TryWriteDigits(Span<char> destination, ReadOnlySpan<char> digits, NumberFormatInfo numberFormat, out int charsWritten)
	{
		charsWritten = 0;

		ReadOnlySpan<char> sign = default;
		if (Significand.Sign < 0)
		{
			sign = numberFormat.NegativeSign;
		}

		// TryFormat has already bounded the whole rendering by Array.MaxLength, so the casts back to
		// int below cannot wrap. The lengths stay widened so that this holds without relying on it.
		if (Exponent >= 0)
		{
			long wholeLength = (long)sign.Length + digits.Length + Exponent;
			if (destination.Length < wholeLength)
			{
				return false;
			}

			sign.CopyTo(destination);
			digits.CopyTo(destination[sign.Length..]);
			destination.Slice(sign.Length + digits.Length, Exponent).Fill('0');
			charsWritten = (int)wholeLength;
			return true;
		}

		ReadOnlySpan<char> separator = numberFormat.NumberDecimalSeparator;
		long fractionalDigits = -(long)Exponent;
		long integralDigits = digits.Length - fractionalDigits;

		// When the exponent consumes every digit the integral part is a single "0" and the
		// fractional part is padded out to the full width with leading zeros.
		long integralLength = integralDigits > 0 ? integralDigits : 1;
		long required = sign.Length + integralLength + separator.Length + fractionalDigits;

		if (destination.Length < required)
		{
			return false;
		}

		// The destination holds the whole rendering, so every length below fits an int.
		int position = 0;
		sign.CopyTo(destination);
		position += sign.Length;

		if (integralDigits > 0)
		{
			int wholeDigits = (int)integralDigits;
			digits[..wholeDigits].CopyTo(destination[position..]);
			position += wholeDigits;
			separator.CopyTo(destination[position..]);
			position += separator.Length;
			digits[wholeDigits..].CopyTo(destination[position..]);
		}
		else
		{
			int padding = (int)(fractionalDigits - digits.Length);
			destination[position++] = '0';
			separator.CopyTo(destination[position..]);
			position += separator.Length;
			destination.Slice(position, padding).Fill('0');
			position += padding;
			digits.CopyTo(destination[position..]);
		}

		charsWritten = (int)required;
		return true;
	}

	/// <summary>
	/// Asserts that the exponents of two numbers match.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	internal static void AssertExponentsMatch(PreciseNumber left, PreciseNumber right) =>
		Debug.Assert(left.Exponent == right.Exponent, $"{nameof(AssertExponentsMatch)}: {left.Exponent} == {right.Exponent}");

	/// <summary>
	/// Negates a number.
	/// </summary>
	/// <param name="value">The number to negate.</param>
	/// <returns>The negated number.</returns>
	public static PreciseNumber Negate(PreciseNumber value)
	{
		return value.Significand.IsZero
			? value
			: new(value.Exponent, -value.Significand);
	}

	/// <summary>
	/// Subtracts one number from another.
	/// </summary>
	/// <param name="left">The number to subtract from.</param>
	/// <param name="right">The number to subtract.</param>
	/// <returns>The result of the subtraction.</returns>
	/// <exception cref="OverflowException">Thrown when the exponents of the operands are further apart than the range of an <see cref="int"/>.</exception>
	public static PreciseNumber Subtract(PreciseNumber left, PreciseNumber right)
	{
		// Zero needs no exponent alignment, and aligning to it would build a significand with as many
		// digits as the other operand's exponent (ktsu-dev/PreciseNumber#137).
		if (right.Significand.IsZero)
		{
			return left;
		}
		else if (left.Significand.IsZero)
		{
			return Negate(right);
		}

		(BigInteger commonLeft, BigInteger commonRight, int commonExponent) = CommonizeSignificands(left, right);
		return new PreciseNumber(commonExponent, commonLeft - commonRight);
	}

	/// <summary>
	/// Adds two numbers.
	/// </summary>
	/// <param name="left">The first number to add.</param>
	/// <param name="right">The second number to add.</param>
	/// <returns>The result of the addition.</returns>
	/// <exception cref="OverflowException">Thrown when the exponents of the operands are further apart than the range of an <see cref="int"/>.</exception>
	public static PreciseNumber Add(PreciseNumber left, PreciseNumber right)
	{
		// Zero needs no exponent alignment, and aligning to it would build a significand with as many
		// digits as the other operand's exponent (ktsu-dev/PreciseNumber#137).
		if (right.Significand.IsZero)
		{
			return left;
		}
		else if (left.Significand.IsZero)
		{
			return right;
		}

		(BigInteger commonLeft, BigInteger commonRight, int commonExponent) = CommonizeSignificands(left, right);
		return new PreciseNumber(commonExponent, commonLeft + commonRight);
	}

	/// <summary>
	/// Digits kept below the last one a precision-bounded sum is wanted to, before a far smaller
	/// operand is collapsed into a single sticky digit.
	/// </summary>
	private const int StickyGuardDigits = 3;

	/// <summary>
	/// Adds two numbers whose sum is only ever going to be rounded to a given number of significant
	/// digits.
	/// </summary>
	/// <param name="left">The first number to add.</param>
	/// <param name="right">The second number to add.</param>
	/// <param name="significantDigits">The precision the caller will round the sum to.</param>
	/// <returns>
	/// The exact sum when the operands are close in magnitude. Otherwise the larger operand plus a
	/// single unit of the smaller one's sign, placed below every digit of the larger operand and
	/// <see cref="StickyGuardDigits"/> below the last digit the caller keeps.
	/// </returns>
	/// <remarks>
	/// <see cref="Add(PreciseNumber, PreciseNumber)"/> is exact, so <c>1 + 1e-4000000</c> scales the
	/// one by <c>10^4000000</c> and builds a four-million-digit significand only for the caller to
	/// round almost all of it away. When the smaller operand lies wholly below the larger one's last
	/// digit and below the caller's rounding position, the exact sum and the sticky sum lie strictly
	/// inside the same gap between neighbouring multiples of that digit. Every rounding boundary at
	/// the caller's precision, or one digit coarser after a halving, is such a multiple, so both
	/// round the same way. Only the sign of the small operand can still matter, and the sticky unit
	/// keeps it.
	/// </remarks>
	internal static PreciseNumber AddToPrecision(PreciseNumber left, PreciseNumber right, int significantDigits)
	{
		if (left.Significand.IsZero || right.Significand.IsZero)
		{
			return Add(left, right);
		}

		long leftMagnitude = (long)left.Exponent + left.SignificantDigits;
		long rightMagnitude = (long)right.Exponent + right.SignificantDigits;
		(PreciseNumber larger, PreciseNumber smaller, long largerMagnitude, long smallerMagnitude) = leftMagnitude >= rightMagnitude
			? (left, right, leftMagnitude, rightMagnitude)
			: (right, left, rightMagnitude, leftMagnitude);

		// The smaller operand is below 10^smallerMagnitude, so it is wholly beneath 10^floor once
		// smallerMagnitude is at most floor.
		long floor = Math.Min(larger.Exponent, largerMagnitude - significantDigits - StickyGuardDigits);
		if (smallerMagnitude > floor || floor - 1 < int.MinValue)
		{
			return Add(left, right);
		}

		return Add(larger, new PreciseNumber((int)(floor - 1), smaller.Significand.Sign));
	}

	/// <summary>
	/// Subtracts one number from another where the difference is only ever going to be rounded to a
	/// given number of significant digits.
	/// </summary>
	/// <param name="left">The number to subtract from.</param>
	/// <param name="right">The number to subtract.</param>
	/// <param name="significantDigits">The precision the caller will round the difference to.</param>
	/// <returns>The difference, as <see cref="AddToPrecision(PreciseNumber, PreciseNumber, int)"/> forms it.</returns>
	internal static PreciseNumber SubtractToPrecision(PreciseNumber left, PreciseNumber right, int significantDigits) =>
		AddToPrecision(left, -right, significantDigits);

	/// <summary>
	/// Multiplies two numbers.
	/// </summary>
	/// <param name="left">The first number to multiply.</param>
	/// <param name="right">The second number to multiply.</param>
	/// <returns>The result of the multiplication.</returns>
	/// <exception cref="OverflowException">Thrown when the product needs an exponent outside the range of an <see cref="int"/>.</exception>
	public static PreciseNumber Multiply(PreciseNumber left, PreciseNumber right)
	{
		if (left.Significand.IsZero || right.Significand.IsZero)
		{
			return Zero;
		}
		else if (left.IsUnit)
		{
			return right;
		}
		else if (right.IsUnit)
		{
			return left;
		}

		// (l * 10^el) * (r * 10^er) == (l * r) * 10^(el + er), so there is no need to scale the
		// operands to a common exponent first; doing so only inflates both significands.
		return new PreciseNumber(checked(left.Exponent + right.Exponent), left.Significand * right.Significand);
	}

	/// <summary>
	/// Divides one number by another.
	/// </summary>
	/// <param name="left">The number to divide.</param>
	/// <param name="right">The number to divide by.</param>
	/// <returns>The result of the division.</returns>
	/// <exception cref="DivideByZeroException">Thrown when <paramref name="right"/> is zero.</exception>
	/// <exception cref="OverflowException">Thrown when the quotient needs an exponent outside the range of an <see cref="int"/>.</exception>
	/// <remarks>
	/// A quotient whose decimal expansion terminates is produced exactly, however many digits that
	/// takes. One that repeats is produced to the precision of the wider operand, and never fewer
	/// than <see cref="MinimumDivisionPrecision"/> significant digits, with the last digit rounded
	/// half away from zero. Use <see cref="Divide(PreciseNumber, PreciseNumber, int)"/> to choose
	/// that precision.
	/// </remarks>
	public static PreciseNumber Divide(PreciseNumber left, PreciseNumber right)
	{
		// Dividing must not silently discard precision the operands already carry.
		int significantDigits = Math.Max(
			Math.Max(left.SignificantDigits, right.SignificantDigits),
			MinimumDivisionPrecision);

		return Divide(left, right, significantDigits);
	}

	/// <summary>
	/// Divides one number by another, to a chosen number of significant digits.
	/// </summary>
	/// <param name="left">The number to divide.</param>
	/// <param name="right">The number to divide by.</param>
	/// <param name="significantDigits">
	/// The number of significant digits to produce when the quotient does not terminate. A quotient
	/// that does terminate is exact regardless of this value.
	/// </param>
	/// <returns>The result of the division.</returns>
	/// <exception cref="DivideByZeroException">Thrown when <paramref name="right"/> is zero.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="significantDigits"/> is less than one.</exception>
	/// <exception cref="OverflowException">Thrown when the quotient needs an exponent outside the range of an <see cref="int"/>.</exception>
	public static PreciseNumber Divide(PreciseNumber left, PreciseNumber right, int significantDigits)
	{
		if (significantDigits < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(significantDigits), significantDigits, "At least one significant digit is required.");
		}

		if (right.Significand.IsZero)
		{
			throw new DivideByZeroException();
		}

		if (left.Significand.IsZero)
		{
			return Zero;
		}

		BigInteger numerator = left.Significand;
		BigInteger denominator = right.Significand;
		int exponent = checked(left.Exponent - right.Exponent);

		// Carry the sign on the numerator so the denominator can be factorized as a positive value.
		if (denominator.Sign < 0)
		{
			numerator = -numerator;
			denominator = -denominator;
		}

		return TryDivideExactly(numerator, denominator, exponent, out PreciseNumber exact)
			? exact
			: DivideToPrecision(numerator, denominator, exponent, significantDigits);
	}

	/// <summary>
	/// Divides exactly, when the quotient has a terminating decimal expansion.
	/// </summary>
	/// <param name="numerator">The numerator, carrying the sign of the quotient.</param>
	/// <param name="denominator">The denominator, which must be positive.</param>
	/// <param name="exponent">The exponent the quotient's significand sits at.</param>
	/// <param name="result">The exact quotient, when there is one.</param>
	/// <returns><c>true</c> if the quotient terminates and <paramref name="result"/> is exact; otherwise <c>false</c>.</returns>
	private static bool TryDivideExactly(BigInteger numerator, BigInteger denominator, int exponent, out PreciseNumber result)
	{
		// A fraction terminates in base ten exactly when its *reduced* denominator is
		// 2^twos * 5^fives, so reduce before factorizing: a denominator factor that cancels against
		// the numerator, as the seven of 91/7 does, leaves a terminating quotient behind and must
		// not keep this off the exact path. The numerator is non-zero here - Divide returns early
		// for a zero dividend - so the greatest common divisor is positive and the denominator
		// stays positive across the reduction.
		BigInteger common = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
		if (!common.IsOne)
		{
			numerator /= common;
			denominator /= common;
		}

		// Most denominators are rejected by the first remainder test, which is why this is worth
		// trying before falling back to a rounded quotient.
		int twos = (int)BigInteger.TrailingZeroCount(denominator);
		BigInteger remaining = denominator >> twos;

		int fives = 0;
		while ((remaining % 5).IsZero)
		{
			remaining /= 5;
			fives++;
		}

		if (!remaining.IsOne)
		{
			result = default;
			return false;
		}

		// 1 / (2^p * 5^q) == (2^(k-p) * 5^(k-q)) / 10^k, where k is the larger of p and q.
		int scale = Math.Max(twos, fives);
		BigInteger significand = numerator * BigInteger.Pow(2, scale - twos) * BigInteger.Pow(5, scale - fives);

		result = new PreciseNumber(checked(exponent - scale), significand);
		return true;
	}

	/// <summary>
	/// Divides to a fixed number of significant digits, rounding the last of them half away from zero.
	/// </summary>
	/// <param name="numerator">The numerator, carrying the sign of the quotient.</param>
	/// <param name="denominator">The denominator, which must be positive.</param>
	/// <param name="exponent">The exponent the quotient's significand sits at.</param>
	/// <param name="significantDigits">The number of significant digits to produce.</param>
	/// <returns>The rounded quotient.</returns>
	private static PreciseNumber DivideToPrecision(BigInteger numerator, BigInteger denominator, int exponent, int significantDigits)
	{
		// A quotient has either digits(numerator) - digits(denominator) digits or one more, so
		// scaling by this much leaves at least one digit past the ones being kept: the digit the
		// rounding decision is made on.
		int scale = significantDigits + 1 - CountDigits(numerator) + CountDigits(denominator);
		BigInteger scaled = scale > 0 ? numerator * Pow10(scale) : numerator;
		int scaledExponent = checked(exponent - Math.Max(scale, 0));

		BigInteger quotient = scaled / denominator;
		int excess = CountDigits(quotient) - significantDigits;

		if (excess <= 0)
		{
			return new PreciseNumber(scaledExponent, quotient);
		}

		BigInteger divisor = Pow10(excess);
		BigInteger kept = BigInteger.DivRem(quotient, divisor, out BigInteger dropped);

		// Round half away from zero. Whatever the division above discarded is worth less than one
		// unit of the dropped digits, so it can never carry the comparison across the halfway mark;
		// at most it turns an exact tie into something above it, which rounds the same way.
		if (BigInteger.Abs(dropped) * 2 >= divisor)
		{
			kept += quotient.Sign;
		}

		return new PreciseNumber(checked(scaledExponent + excess), kept);
	}

	/// <summary>
	/// Computes the modulus of two numbers.
	/// </summary>
	/// <param name="left">The number to divide.</param>
	/// <param name="right">The number to divide by.</param>
	/// <returns>The modulus of the two numbers.</returns>
	/// <exception cref="OverflowException">Thrown when the exponents of the operands are further apart than the range of an <see cref="int"/>.</exception>
	public static PreciseNumber Mod(PreciseNumber left, PreciseNumber right)
	{
		if (right.Significand.IsZero)
		{
			throw new DivideByZeroException();
		}

		if (Compare(left, right) == 0)
		{
			return Zero;
		}

		// A dividend with a smaller magnitude than the divisor leaves itself as the remainder,
		// so no exponent alignment is needed.
		if (Compare(left.Abs(), right.Abs()) < 0)
		{
			return left;
		}

		if (left.Exponent > right.Exponent)
		{
			// Scale the dividend with modular exponentiation so that a large exponent gap never
			// materializes a power of ten.
			int gap = checked(left.Exponent - right.Exponent);
			BigInteger modulus = BigInteger.Abs(right.Significand);
			BigInteger scaled = left.Significand % modulus * BigInteger.ModPow(10, gap, modulus) % modulus;

			return new PreciseNumber(right.Exponent, scaled);
		}

		(BigInteger commonLeft, BigInteger commonRight, int commonExponent) = CommonizeSignificands(left, right);

		return new PreciseNumber(commonExponent, BigInteger.Remainder(commonLeft, commonRight));
	}

	/// <summary>
	/// Increments the specified <see cref="PreciseNumber"/> by one.
	/// </summary>
	/// <param name="value">The <see cref="PreciseNumber"/> to increment.</param>
	/// <returns>A new <see cref="PreciseNumber"/> that is the result of incrementing the specified value by one.</returns>
	public static PreciseNumber Increment(PreciseNumber value) =>
	value + One;

	/// <summary>
	/// Decrements the specified <see cref="PreciseNumber"/> by one.
	/// </summary>
	/// <param name="value">The <see cref="PreciseNumber"/> to decrement.</param>
	/// <returns>A new <see cref="PreciseNumber"/> that is the result of decrementing the specified value by one.</returns>
	public static PreciseNumber Decrement(PreciseNumber value) =>
	value - One;

	/// <summary>
	/// Returns the unary plus of a number.
	/// </summary>
	/// <param name="value">The number.</param>
	/// <returns>The unary plus of the number.</returns>
	public static PreciseNumber Plus(PreciseNumber value) =>
		value;

	/// <summary>
	/// Determines whether one number is greater than another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the first number is greater than the second; otherwise, <c>false</c>.</returns>
	public static bool GreaterThan(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) > 0;

	/// <summary>
	/// Determines whether one number is greater than or equal to another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the first number is greater than or equal to the second; otherwise, <c>false</c>.</returns>
	public static bool GreaterThanOrEqual(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) >= 0;

	/// <summary>
	/// Determines whether one number is less than another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the first number is less than the second; otherwise, <c>false</c>.</returns>
	public static bool LessThan(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) < 0;

	/// <summary>
	/// Determines whether one number is less than or equal to another.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the first number is less than or equal to the second; otherwise, <c>false</c>.</returns>
	public static bool LessThanOrEqual(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) <= 0;

	/// <summary>
	/// Determines whether two numbers are equal.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the two numbers are equal; otherwise, <c>false</c>.</returns>
	public static bool Equal(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) == 0;

	/// <summary>
	/// Determines whether two numbers are not equal.
	/// </summary>
	/// <param name="left">The first number.</param>
	/// <param name="right">The second number.</param>
	/// <returns><c>true</c> if the two numbers are not equal; otherwise, <c>false</c>.</returns>
	public static bool NotEqual(PreciseNumber left, PreciseNumber right) =>
		Compare(left, right) != 0;

	/// <summary>
	/// Returns the larger of two numbers.
	/// </summary>
	/// <param name="x">The first number.</param>
	/// <param name="y">The second number.</param>
	/// <returns>The larger of the two numbers.</returns>
	public static PreciseNumber Max(PreciseNumber x, PreciseNumber y) => x > y ? x : y;

	/// <summary>
	/// Returns the smaller of two numbers.
	/// </summary>
	/// <param name="x">The first number.</param>
	/// <param name="y">The second number.</param>
	/// <returns>The smaller of the two numbers.</returns>
	public static PreciseNumber Min(PreciseNumber x, PreciseNumber y) => x < y ? x : y;

	/// <summary>
	/// Clamps a number to the specified minimum and maximum values.
	/// </summary>
	/// <param name="value">The number to clamp.</param>
	/// <param name="min">The minimum value.</param>
	/// <param name="max">The maximum value.</param>
	/// <returns>The clamped number.</returns>
	/// <exception cref="ArgumentException"><paramref name="min"/> is greater than <paramref name="max"/>.</exception>
	public static PreciseNumber Clamp(PreciseNumber value, PreciseNumber min, PreciseNumber max) =>
		value.Clamp(min, max);

	/// <summary>
	/// Rounds a number to the specified number of decimal digits.
	/// </summary>
	/// <param name="value">The number to round.</param>
	/// <param name="decimalDigits">The number of decimal digits to round to.</param>
	/// <returns>The rounded number.</returns>
	public static PreciseNumber Round(PreciseNumber value, int decimalDigits) =>
		value.Round(decimalDigits);

	/// <summary>Rounds a number to a decimal place using the specified rounding convention.</summary>
	/// <param name="value">The number to round.</param>
	/// <param name="decimalDigits">The decimal places to keep. Negative values round left of the units.</param>
	/// <param name="mode">How to round the discarded digits.</param>
	/// <returns>The rounded number.</returns>
	public static PreciseNumber Round(PreciseNumber value, int decimalDigits, MidpointRounding mode) =>
		value.Round(decimalDigits, mode);

	/// <summary>
	/// Returns the square of the current number.
	/// </summary>
	/// <returns>A new instance of <see cref="PreciseNumber"/> that is the square of the current instance.</returns>
	public PreciseNumber Squared() => this * this;

	/// <summary>
	/// Returns the cube of the current number.
	/// </summary>
	/// <returns>A new instance of <see cref="PreciseNumber"/> that is the cube of the current instance.</returns>
	public PreciseNumber Cubed() => Squared() * this;

	/// <summary>
	/// Returns the result of raising the current number to the specified power.
	/// </summary>
	/// <param name="power">The power to raise the number to.</param>
	/// <returns>A new instance of <see cref="PreciseNumber"/> that is the result of raising the current instance to the specified power.</returns>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when the current instance is negative and <paramref name="power"/> is not an integer.</exception>
	/// <exception cref="DivideByZeroException">Thrown when the current instance is zero and <paramref name="power"/> is negative.</exception>
	/// <exception cref="OverflowException">Thrown when the result needs an exponent outside the range of an <see cref="int"/>.</exception>
	/// <remarks>
	/// An integer power is exact, by repeated squaring. A fractional power is
	/// <c>exp(power · ln x)</c>, produced to the significant digits of the wider operand and never
	/// fewer than <see cref="MinimumDivisionPrecision"/>.
	/// </remarks>
	public PreciseNumber Pow(PreciseNumber power)
	{
		if (power.Significand.IsZero)
		{
			return One;
		}
		else if (Significand.IsZero)
		{
			return PowOfZero(power);
		}
		else if (IsUnit)
		{
			return One;
		}

		if (IsInteger(power))
		{
			return IntegerPow(power);
		}

		// A fractional power is exp(y · ln x), which has no real value for a negative base. There are
		// no complex results here, so this is rejected rather than quietly returned as a NaN.
		if (Significand.Sign < 0)
		{
			throw DomainError(nameof(power), power, NegativeBaseMessage);
		}

		int significantDigits = Math.Max(
			Math.Max(SignificantDigits, power.SignificantDigits),
			MinimumDivisionPrecision);

		return FractionalPow(this, power, significantDigits);
	}

	/// <summary>
	/// Returns the current number raised to an integer power, exactly.
	/// </summary>
	/// <param name="power">The integer power, which is not zero.</param>
	/// <returns>The current number raised to <paramref name="power"/>.</returns>
	/// <exception cref="OverflowException">Thrown when the result needs an exponent outside the range of an <see cref="int"/>.</exception>
	private PreciseNumber IntegerPow(PreciseNumber power)
	{
		// (-1)^n is ±1 by parity alone. Answering it here keeps an exponent too large for an int, which
		// the loop below cannot count down, from throwing for a result that is always in range.
		if (Exponent == 0 && Significand == BigInteger.MinusOne)
		{
			return IsEvenInteger(power) ? One : NegativeOne;
		}

		// Exponentiation by squaring: O(log n) multiplications instead of O(n).
		PreciseNumber result = One;
		PreciseNumber factor = this;

		for (int remaining = power.Abs().To<int>(); remaining > 0; remaining >>= 1)
		{
			if ((remaining & 1) != 0)
			{
				result *= factor;
			}

			if (remaining > 1)
			{
				factor = factor.Squared();
			}
		}

		return power.Significand.Sign < 0 ? One / result : result;
	}

	/// <summary>
	/// Returns zero raised to a non-zero power.
	/// </summary>
	/// <param name="power">The non-zero power.</param>
	/// <returns>Zero, for a positive <paramref name="power"/>.</returns>
	/// <exception cref="DivideByZeroException">Thrown when <paramref name="power"/> is negative, since that is one over zero, as for <c>One / Zero</c>.</exception>
	private static PreciseNumber PowOfZero(PreciseNumber power) =>
		power.Significand.Sign < 0
			? throw new DivideByZeroException()
			: Zero;

	/// <inheritdoc/>
	public static PreciseNumber operator -(PreciseNumber value) =>
		Negate(value);

	/// <inheritdoc/>
	public static PreciseNumber operator -(PreciseNumber left, PreciseNumber right) =>
		Subtract(left, right);

	/// <inheritdoc/>
	public static PreciseNumber operator *(PreciseNumber left, PreciseNumber right) =>
		Multiply(left, right);

	/// <inheritdoc/>
	public static PreciseNumber operator /(PreciseNumber left, PreciseNumber right) =>
		Divide(left, right);

	/// <inheritdoc/>
	public static PreciseNumber operator +(PreciseNumber value) =>
		Plus(value);

	/// <inheritdoc/>
	public static PreciseNumber operator +(PreciseNumber left, PreciseNumber right) =>
		Add(left, right);

	/// <inheritdoc/>
	public static bool operator >(PreciseNumber left, PreciseNumber right) =>
		GreaterThan(left, right);

	/// <inheritdoc/>
	public static bool operator <(PreciseNumber left, PreciseNumber right) =>
		LessThan(left, right);

	/// <inheritdoc/>
	public static bool operator >=(PreciseNumber left, PreciseNumber right) =>
		GreaterThanOrEqual(left, right);

	/// <inheritdoc/>
	public static bool operator <=(PreciseNumber left, PreciseNumber right) =>
		LessThanOrEqual(left, right);

	/// <inheritdoc/>
	public static PreciseNumber operator %(PreciseNumber left, PreciseNumber right) =>
		Mod(left, right);

	/// <inheritdoc/>
	public static PreciseNumber operator --(PreciseNumber value) =>
		Decrement(value);

	/// <inheritdoc/>
	public static PreciseNumber operator ++(PreciseNumber value) =>
		Increment(value);

	/// <summary>
	/// Asserts that a type implements a specified generic interface.
	/// </summary>
	/// <param name="type">The type to check.</param>
	/// <param name="genericInterface">The generic interface to check for.</param>
	/// <exception cref="ArgumentException">Thrown when the specified type does not implement the generic interface.</exception>
	internal static void AssertDoesImplementGenericInterface(Type type, Type genericInterface) =>
		Debug.Assert(DoesImplementGenericInterface(type, genericInterface), $"{type.Name} does not implement {genericInterface.Name}");

	/// <summary>
	/// Determines whether a type implements a specified generic interface.
	/// </summary>
	/// <param name="type">The type to check.</param>
	/// <param name="genericInterface">The generic interface to check for.</param>
	/// <returns><c>true</c> if the type implements the generic interface; otherwise, <c>false</c>.</returns>
	/// <exception cref="ArgumentException">Thrown when the specified type is not a valid generic interface.</exception>
	internal static bool DoesImplementGenericInterface(Type type, Type genericInterface)
	{
		bool genericInterfaceIsValid = genericInterface.IsInterface && genericInterface.IsGenericType;

		return genericInterfaceIsValid
			? Array.Exists(type.GetInterfaces(), x => x.IsGenericType && x.GetGenericTypeDefinition() == genericInterface)
			: throw new ArgumentException($"{genericInterface.Name} is not a generic interface");
	}

	/// <summary>
	/// Converts the current number to the specified numeric type.
	/// </summary>
	/// <typeparam name="TOutput">The type to convert to. Must implement <see cref="INumber{TOutput}"/>.</typeparam>
	/// <returns>The converted value of the number as type <typeparamref name="TOutput"/>.</returns>
	/// <exception cref="OverflowException">
	/// Thrown if the target type is an integer type or <see cref="decimal"/> and cannot represent the value.
	/// </exception>
	/// <remarks>
	/// Built-in numeric types and <see cref="BigInteger"/> convert as
	/// <see cref="TryConvertToChecked{TOther}(PreciseNumber, out TOther)"/> describes: integer types truncate
	/// toward zero, and binary floating point types, <see cref="System.Runtime.InteropServices.NFloat"/>
	/// included, are correctly rounded. Any other type is built from the significand and a
	/// <see cref="double"/> power of ten, and is limited to that precision; it must support
	/// <c>CreateChecked</c> from <see cref="BigInteger"/> and <see cref="double"/>, or this throws
	/// <see cref="NotSupportedException"/>.
	/// </remarks>
	public TOutput To<TOutput>()
		where TOutput : INumber<TOutput> =>
		TryConvertTo<TOutput>(this, ConversionMode.Checked, out TOutput? result)
		? result
		: TOutput.CreateChecked(Significand) * TOutput.CreateChecked(Math.Pow(Base10, Exponent));
}
