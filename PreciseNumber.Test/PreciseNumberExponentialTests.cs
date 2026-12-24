// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Globalization;
using System.Linq;
using System.Numerics;

/// <summary>
/// Covers <see cref="IExponentialFunctions{TSelf}"/>, <see cref="ILogarithmicFunctions{TSelf}"/> and
/// <see cref="IPowerFunctions{TSelf}"/> on <see cref="PreciseNumber"/>.
/// </summary>
/// <remarks>
/// The digit-for-digit assertions carry published values rather than values this library produced,
/// so a change that makes the series agree with themselves but not with mathematics still fails.
/// <para>
/// Several of these assertions exist specifically to pin the type's precision claim. Before these
/// functions were implemented on the significand, a fractional power went out to
/// <see cref="Math.Log(double)"/> and <see cref="Math.Exp(double)"/> and came back with about
/// fifteen correct digits wearing a fifty-digit type. Any assertion here that compares fifty
/// published digits against a fractional power or an exponential fails outright on that
/// implementation — it does not merely drift in the last place.
/// </para>
/// </remarks>
[TestClass]
public class PreciseNumberExponentialTests
{
	/// <summary>
	/// The first fifty significant digits of the natural logarithm of two, ten and three halves.
	/// </summary>
	private const string Ln2Digits = "69314718055994530941723212145817656807550013436026";
	private const string Ln10Digits = "23025850929940456840179914546843642076011014886288";
	private const string Ln1Point5Digits = "40546510810816438197801311546434913657199042346249";

	/// <summary>
	/// The first fifty significant digits of e squared, and of e to the power of minus 3.7.
	/// </summary>
	private const string ESquaredDigits = "73890560989306502272304274605750078131803155705518";
	private const string ExpNegative3Point7Digits = "24723526470339391202757382983402629344505070337871";

	/// <summary>
	/// The first fifty significant digits of two to the half, ten to the third, and two to the 3.5.
	/// </summary>
	private const string Root2Digits = "14142135623730950488016887242096980785696718753769";
	private const string CubeRoot10Digits = "21544346900318837217592935665193504952593449421921";
	private const string TwoToThreeAndAHalfDigits = "11313708498984760390413509793677584628557375003016";

	/// <summary>
	/// The first fifty significant digits of the base-10 logarithm of two, and the base-2 logarithm of ten.
	/// </summary>
	private const string Log10Of2Digits = "30102999566398119521373889472449302676818988146211";
	private const string Log2Of10Digits = "33219280948873623478703194294893901758648313930246";

	private static PreciseNumber Parse(string text) =>
		PreciseNumber.Parse(text, CultureInfo.InvariantCulture);

	private static string Digits(PreciseNumber value) =>
		value.Significand.ToString(CultureInfo.InvariantCulture);

	/// <summary>
	/// Asserts that two values agree to a number of significant digits, comparing relative to the
	/// expected magnitude so the assertion means the same thing at every exponent.
	/// </summary>
	private static void AssertAgreesTo(PreciseNumber expected, PreciseNumber actual, int digits, string message)
	{
		PreciseNumber difference = PreciseNumber.Abs(actual - expected);
		PreciseNumber tolerance = PreciseNumber.Abs(expected) * Parse($"1E-{digits.ToString(CultureInfo.InvariantCulture)}");

		Assert.IsTrue(
			difference <= tolerance,
			$"{message}: expected {expected}, got {actual}, which differs by {difference}");
	}

	/// <summary>
	/// A spread of magnitudes and digit counts, including values whose significands are far wider
	/// than a <see cref="double"/> can hold.
	/// </summary>
	private static PreciseNumber[] Sweep() =>
	[
		Parse("1.0000000000000000000000000000000000000000000000001"),
		Parse("1.5"),
		Parse("2"),
		Parse("3.1622776601683793319988935444327185337195551393252"),
		Parse("7"),
		Parse("9.9999999999999999999999999999999999999999999999999"),
		Parse("123.456789012345678901234567890123456789012345"),
		Parse("0.000000000000000000000000000000000000000000001234567"),
		Parse("6.02214076E23"),
		Parse("1E-300"),
		Parse("1E300"),
	];

	/// <summary>
	/// Arguments for the <c>M1</c>/<c>P1</c> inversion, spanning both signs on either side of the
	/// magnitude at which those functions stop summing their own series and defer to
	/// <c>Exp</c>/<c>Log</c>.
	/// </summary>
	private static PreciseNumber[] InversionSweep() =>
	[
		Parse("1E-30"),
		Parse("-1E-30"),
		Parse("0.25"),
		Parse("-0.25"),
		Parse("3"),
		Parse("-3"),
	];

	[TestMethod]
	public void TestLogMatchesPublishedDigits()
	{
		Assert.AreEqual(Ln2Digits, Digits(PreciseNumber.Log(2.ToPreciseNumber(), 50)), "Log(2) is wrong");
		Assert.AreEqual(Ln10Digits, Digits(PreciseNumber.Log(10.ToPreciseNumber(), 50)), "Log(10) is wrong");
		Assert.AreEqual(Ln1Point5Digits, Digits(PreciseNumber.Log(Parse("1.5"), 50)), "Log(1.5) is wrong");
	}

	[TestMethod]
	public void TestLogAgreesWithTheStoredConstants()
	{
		// The constants were sourced independently of the series, so agreeing with them at fifty
		// digits is a check on the series rather than on itself.
		Assert.AreEqual(PreciseNumber.Ln2To(50), PreciseNumber.Log(2.ToPreciseNumber(), 50), "Log(2) disagrees with Ln2");
		Assert.AreEqual(PreciseNumber.Ln10To(50), PreciseNumber.Log(10.ToPreciseNumber(), 50), "Log(10) disagrees with Ln10");
	}

	[TestMethod]
	public void TestLogPlacesTheDecimalPoint()
	{
		Assert.AreEqual("0.69314718055994530941723212145817656807550013436026", PreciseNumber.Log(2.ToPreciseNumber(), 50).ToString());
		Assert.AreEqual("0.6931471806", PreciseNumber.Log(2.ToPreciseNumber(), 10).ToString());
	}

	[TestMethod]
	public void TestLogOfOneIsExactlyZero() =>
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Log(PreciseNumber.One));

	[TestMethod]
	public void TestLogRejectsValuesOutsideItsDomain()
	{
		// There is no NaN and no infinity to return, so the domain is enforced rather than encoded.
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Log(PreciseNumber.Zero));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Log(PreciseNumber.NegativeOne));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Log(2.ToPreciseNumber(), 0));
	}

	[TestMethod]
	public void TestLogInABaseNamesTheArgumentOutsideTheDomain()
	{
		// The base is passed on to the single-argument Log, whose guard names x, so each argument has
		// to be checked under its own name first.
		ArgumentOutOfRangeException negativeBase = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
			() => PreciseNumber.Log(5.ToPreciseNumber(), (-2).ToPreciseNumber()));
		Assert.AreEqual("newBase", negativeBase.ParamName);
		Assert.AreEqual("-2E+000", negativeBase.ActualValue);

		ArgumentOutOfRangeException zeroBase = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
			() => PreciseNumber.Log(5.ToPreciseNumber(), PreciseNumber.Zero, 20));
		Assert.AreEqual("newBase", zeroBase.ParamName);

		ArgumentOutOfRangeException negativeValue = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
			() => PreciseNumber.Log((-5).ToPreciseNumber(), 2.ToPreciseNumber()));
		Assert.AreEqual("x", negativeValue.ParamName);

		// A base of one is still a division by its zero logarithm.
		Assert.ThrowsExactly<DivideByZeroException>(() => PreciseNumber.Log(5.ToPreciseNumber(), PreciseNumber.One));
	}

	[TestMethod]
	public void TestExpMatchesPublishedDigits()
	{
		Assert.AreEqual(ESquaredDigits, Digits(PreciseNumber.Exp(2.ToPreciseNumber(), 50)), "Exp(2) is wrong");
		Assert.AreEqual(ExpNegative3Point7Digits, Digits(PreciseNumber.Exp(Parse("-3.7"), 50)), "Exp(-3.7) is wrong");
	}

	[TestMethod]
	public void TestExpOfZeroAndOne()
	{
		Assert.AreEqual(PreciseNumber.One, PreciseNumber.Exp(PreciseNumber.Zero));
		Assert.AreEqual(PreciseNumber.ETo(50), PreciseNumber.Exp(PreciseNumber.One, 50));
	}

	[TestMethod]
	public void TestExpAndLogRoundTripAcrossASweep()
	{
		// The logarithm is carried wider than the answer is wanted, because Exp inverts an absolute
		// error into a relative one: ln(1E-300) has three integer digits, so a fifty-digit logarithm
		// only pins forty-seven digits of the value it came from.
		foreach (PreciseNumber value in Sweep())
		{
			PreciseNumber roundTripped = PreciseNumber.Exp(PreciseNumber.Log(value, 60), 60);
			AssertAgreesTo(value, roundTripped, 49, $"Exp(Log({value})) did not return its argument");
		}
	}

	[TestMethod]
	public void TestLogAndExpRoundTripAcrossASweep()
	{
		// Log of an exponential, rather than the other way round, so the range reduction inside Exp
		// is the thing being inverted. The sweep is projected to the exponents themselves, since
		// the value it came from plays no further part.
		foreach (PreciseNumber exponent in Sweep().Select(value => PreciseNumber.Log(value, 50)))
		{
			AssertAgreesTo(exponent, PreciseNumber.Log(PreciseNumber.Exp(exponent, 50), 50), 48, $"Log(Exp({exponent})) did not return its argument");
		}
	}

	[TestMethod]
	public void TestPowWithAnIntegerExponentStaysExact()
	{
		// The integer path is exact today and must not be traded away for the fractional one. An
		// exact answer has no tolerance to compare against, so this is equality, not agreement.
		foreach (PreciseNumber value in Sweep())
		{
			Assert.AreEqual(value.Squared(), value.Pow(2.ToPreciseNumber()), $"Pow({value}, 2) is not exactly its square");
			Assert.AreEqual(value.Cubed(), value.Pow(3.ToPreciseNumber()), $"Pow({value}, 3) is not exactly its cube");
		}

		Assert.AreEqual(Parse("1024"), 2.ToPreciseNumber().Pow(10.ToPreciseNumber()), "Pow(2, 10) is not exactly 1024");
	}

	[TestMethod]
	public void TestPowWithAFractionalExponentMatchesPublishedDigits()
	{
		Assert.AreEqual(Root2Digits, Digits(2.ToPreciseNumber().Pow(Parse("0.5"))), "Pow(2, 0.5) is wrong");
		Assert.AreEqual(CubeRoot10Digits, Digits(PreciseNumber.Pow(10.ToPreciseNumber(), PreciseNumber.Divide(PreciseNumber.One, 3.ToPreciseNumber(), 55)).ReduceSignificance(50)), "Pow(10, 1/3) is wrong");
		Assert.AreEqual(TwoToThreeAndAHalfDigits, Digits(2.ToPreciseNumber().Pow(Parse("3.5"))), "Pow(2, 3.5) is wrong");
	}

	[TestMethod]
	public void TestPowWithAFractionalExponentRoundsOnceFromAGuardedWidth()
	{
		// Each true value continues "…49…" just past the fiftieth digit. Rounding to one spare digit
		// and then to fifty turns that 4 into a 5 and carries it, so the last digit comes out one high.
		Assert.AreEqual("82819079927272797492502657693332697523603074579416", Digits(19.ToPreciseNumber().Pow(Parse("1.5"))), "Pow(19, 1.5) is misrounded");
		Assert.AreEqual("16431676725154983403709093484024064018582340849939", Digits(30.ToPreciseNumber().Pow(Parse("1.5"))), "Pow(30, 1.5) is misrounded");
		Assert.AreEqual("16079664639848680625219093575785418730625364814757", Digits(2957.ToPreciseNumber().Pow(Parse("1.5"))), "Pow(2957, 1.5) is misrounded");
	}

	[TestMethod]
	public void TestPowWithAFractionalExponentAgreesWithTheRoots()
	{
		// Two independent routes to the same answer: the integer Newton root on the significand, and
		// exp(y · ln x). Fifteen of these digits would agree under a double fallback; forty-eight
		// only agree if neither route went near one.
		foreach (PreciseNumber value in Sweep())
		{
			AssertAgreesTo(PreciseNumber.Sqrt(value, 50), value.Pow(Parse("0.5")), 48, $"Pow({value}, 0.5) disagrees with Sqrt");
		}
	}

	[TestMethod]
	public void TestPowRejectsAFractionalPowerOfANegativeValue()
	{
		// An odd integer power of a negative value is real and still allowed.
		Assert.AreEqual(Parse("-8"), Parse("-2").Pow(3.ToPreciseNumber()));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Parse("-2").Pow(Parse("0.5")));
	}

	[TestMethod]
	public void TestPowOfZeroToANegativePowerThrowsLikeDivision()
	{
		// Zero to a negative power is one over zero, which One / Zero and RootN(0, -n) already reject.
		Assert.ThrowsExactly<DivideByZeroException>(() => PreciseNumber.Zero.Pow(PreciseNumber.NegativeOne));
		Assert.ThrowsExactly<DivideByZeroException>(() => PreciseNumber.Zero.Pow(Parse("-0.5")));
		Assert.ThrowsExactly<DivideByZeroException>(() => PreciseNumber.Pow(PreciseNumber.Zero, Parse("-2")));
		Assert.ThrowsExactly<DivideByZeroException>(() => PreciseNumber.Pow(PreciseNumber.Zero, Parse("-0.5")));

		// A positive power of zero is still zero, and the zero power of anything is still one.
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Pow(PreciseNumber.Zero, 2.ToPreciseNumber()));
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Pow(PreciseNumber.Zero, Parse("0.5")));
		Assert.AreEqual(PreciseNumber.One, PreciseNumber.Pow(PreciseNumber.Zero, PreciseNumber.Zero));
	}

	[TestMethod]
	public void TestExpM1KeepsTheDigitsOfASmallArgument()
	{
		// Computed as Exp(x) - 1 this is exactly zero: every digit of the answer lies below the last
		// digit the subtraction kept.
		PreciseNumber result = PreciseNumber.ExpM1(Parse("1E-30"), 50);

		Assert.AreNotEqual(PreciseNumber.Zero, result, "ExpM1 of a small argument collapsed to zero");
		AssertAgreesTo(Parse("1.0000000000000000000000000000005E-30"), result, 40, "ExpM1(1E-30) is wrong");
	}

	[TestMethod]
	public void TestLogP1KeepsTheDigitsOfASmallArgument()
	{
		PreciseNumber result = PreciseNumber.LogP1(Parse("1E-30"), 50);

		Assert.AreNotEqual(PreciseNumber.Zero, result, "LogP1 of a small argument collapsed to zero");
		AssertAgreesTo(Parse("9.999999999999999999999999999995E-31"), result, 40, "LogP1(1E-30) is wrong");
	}

	[TestMethod]
	public void TestExpM1AndLogP1InvertEachOther()
	{
		foreach (PreciseNumber value in InversionSweep())
		{
			AssertAgreesTo(value, PreciseNumber.LogP1(PreciseNumber.ExpM1(value, 55), 55), 45, $"LogP1(ExpM1({value})) did not return its argument");
		}
	}

	[TestMethod]
	public void TestExp10OfAnIntegerIsAnExponentAndNothingElse()
	{
		PreciseNumber result = PreciseNumber.Exp10(50.ToPreciseNumber());

		Assert.AreEqual(BigInteger.One, result.Significand, "Exp10 of an integer ran a series instead of shifting the exponent");
		Assert.AreEqual(50, result.Exponent);
		Assert.AreEqual(1, result.SignificantDigits);
		Assert.AreEqual(Parse("1E-30"), PreciseNumber.Exp10(Parse("-30")));
	}

	[TestMethod]
	public void TestExp10AndLog10InvertEachOther()
	{
		AssertAgreesTo(Parse("2"), PreciseNumber.Exp10(PreciseNumber.Log10(2.ToPreciseNumber(), 50), 50), 48, "Exp10(Log10(2)) did not return two");
		Assert.AreEqual(Log10Of2Digits, Digits(PreciseNumber.Log10(2.ToPreciseNumber(), 50)), "Log10(2) is wrong");
	}

	[TestMethod]
	public void TestLog10OfAPowerOfTenIsExact()
	{
		// The exponent is the whole answer, so no series runs and nothing is rounded.
		Assert.AreEqual(50.ToPreciseNumber(), PreciseNumber.Log10(Parse("1E50")));
		Assert.AreEqual(Parse("-30"), PreciseNumber.Log10(Parse("1E-30")));
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Log10(PreciseNumber.One));
		Assert.AreEqual(3.ToPreciseNumber(), PreciseNumber.Log10(Parse("1000")));
	}

	[TestMethod]
	public void TestLog2MatchesPublishedDigits()
	{
		Assert.AreEqual(Log2Of10Digits, Digits(PreciseNumber.Log2(10.ToPreciseNumber(), 50)), "Log2(10) is wrong");
		AssertAgreesTo(10.ToPreciseNumber(), PreciseNumber.Log2(Parse("1024"), 50), 48, "Log2(1024) is wrong");
	}

	[TestMethod]
	public void TestLogInAChosenBase()
	{
		AssertAgreesTo(3.ToPreciseNumber(), PreciseNumber.Log(Parse("1000"), 10.ToPreciseNumber(), 50), 48, "Log(1000, 10) is wrong");
		AssertAgreesTo(Parse("0.5"), PreciseNumber.Log(3.ToPreciseNumber(), 9.ToPreciseNumber(), 50), 48, "Log(3, 9) is wrong");
	}

	[TestMethod]
	public void TestExp2MatchesPublishedDigits()
	{
		Assert.AreEqual(TwoToThreeAndAHalfDigits, Digits(PreciseNumber.Exp2(Parse("3.5"), 50)), "Exp2(3.5) is wrong");

		// An integer exponent goes through repeated squaring, which is exact.
		Assert.AreEqual(Parse("1024"), PreciseNumber.Exp2(10.ToPreciseNumber()));
		Assert.AreEqual(PreciseNumber.One, PreciseNumber.Exp2(PreciseNumber.Zero));
	}

	[TestMethod]
	public void TestExp2RoundsTheLastDigitOfALargeFractionalPower()
	{
		// x·ln2 scales the error in ln2 by |x|, so a fractional power with ten integer digits needs
		// ln2 widened by those digits or the digit the final rounding turns on is wrong. The values
		// are too large to print, so compare the significand and exponent directly.
		AssertExp2(Parse("7000000000.5"), 3, 629, 2107209967);
		AssertExp2(Parse("-6000000000.5"), 5, 73383, -1806179979);

		static void AssertExp2(PreciseNumber x, int digits, int expectedSignificand, int expectedExponent)
		{
			PreciseNumber actual = PreciseNumber.Exp2(x, digits);
			PreciseNumber reference = PreciseNumber.Exp2(x, digits + 40).ReduceSignificance(digits);

			Assert.AreEqual(new BigInteger(expectedSignificand), actual.Significand, $"Exp2({x}, {digits}) significand is wrong");
			Assert.AreEqual(expectedExponent, actual.Exponent, $"Exp2({x}, {digits}) exponent is wrong");
			Assert.AreEqual(reference.Significand, actual.Significand, $"Exp2({x}, {digits}) disagrees with the wider computation");
		}
	}

	[TestMethod]
	public void TestExp2OfALargeIntegerHonoursThePrecision()
	{
		// An integer power used to go through exact squaring of an int exponent, so these threw
		// while their fractional neighbours returned at once.
		Assert.AreEqual(Parse("4.44E2107209969"), PreciseNumber.Exp2(Parse("7000000000"), 3), "Exp2(7000000000, 3) is wrong");
		Assert.AreEqual(Parse("1.0378E-1806179974"), PreciseNumber.Exp2(Parse("-6000000000"), 5), "Exp2(-6000000000, 5) is wrong");

		System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
		PreciseNumber large = PreciseNumber.Exp2(Parse("5000000"), 10);
		stopwatch.Stop();
		Assert.AreEqual(Parse("9.513052773E1505149"), large, "Exp2(5000000, 10) is wrong");
		Assert.IsLessThan(500L, stopwatch.ElapsedMilliseconds, $"Exp2(5000000, 10) took {stopwatch.ElapsedMilliseconds} ms");
	}

	[TestMethod]
	public void TestExp2OfAnIntegerIsTheExactPowerRounded()
	{
		Assert.AreEqual(Parse("0.125"), PreciseNumber.Exp2(Parse("-3"), 50), "Exp2(-3) is not exact");
		Assert.AreEqual(Parse("1267650600228229401496703205376"), PreciseNumber.Exp2(100.ToPreciseNumber(), 50), "Exp2(100) is not exact when it fits");
		foreach (int n in new[] { 100, 333, 1000, 9999, 10000, 12345, -100, -9999, -10000, -12345 })
		{
			foreach (int digits in new[] { 3, 10, 25 })
			{
				PreciseNumber expected = 2.ToPreciseNumber().Pow(n.ToPreciseNumber()).ReduceSignificance(digits);
				Assert.AreEqual(expected, PreciseNumber.Exp2(n.ToPreciseNumber(), digits), $"Exp2({n}, {digits}) is not the exact power rounded");
			}
		}
	}

	[TestMethod]
	public void TestExp2M1AndExp10M1KeepTheDigitsOfASmallArgument()
	{
		// Published values, not the first-order approximations x·ln2 and x·ln10 — those only agree
		// to thirty digits, which would let a second-order error through unnoticed.
		AssertAgreesTo(
			Parse("6.931471805599453094172321214584167945824592350726E-31"),
			PreciseNumber.Exp2M1(Parse("1E-30"), 50),
			48,
			"Exp2M1(1E-30) is wrong");

		AssertAgreesTo(
			Parse("2.3025850929940456840179914546870151566563406876341E-30"),
			PreciseNumber.Exp10M1(Parse("1E-30"), 50),
			48,
			"Exp10M1(1E-30) is wrong");
	}

	[TestMethod]
	public void TestLog2P1AndLog10P1KeepTheDigitsOfASmallArgument()
	{
		AssertAgreesTo(
			Parse("1.4426950408889634073599246810011707899062014724493E-30"),
			PreciseNumber.Log2P1(Parse("1E-30"), 50),
			48,
			"Log2P1(1E-30) is wrong");

		AssertAgreesTo(
			Parse("4.3429448190325182765112891891638793505344537988984E-31"),
			PreciseNumber.Log10P1(Parse("1E-30"), 50),
			48,
			"Log10P1(1E-30) is wrong");
	}

	[TestMethod]
	public void TestLogInABaseRoundsATerminatingQuotientToTheDigitsAskedFor()
	{
		// ln 1e5 / ln 1e4 is exactly 1.25 once both logarithms are carried to the same working width,
		// so an unrounded Divide hands back three digits for a one-digit request.
		PreciseNumber oneDigit = PreciseNumber.Log(Parse("1E5"), Parse("1E4"), 1);
		Assert.AreEqual(PreciseNumber.One, oneDigit, "Log(1E5, 1E4, 1) is wrong");
		Assert.AreEqual(1, oneDigit.SignificantDigits, "Log(1E5, 1E4, 1) returned more digits than asked for");

		PreciseNumber twoDigits = PreciseNumber.Log(Parse("1E5"), Parse("1E4"), 2);
		Assert.AreEqual(2, twoDigits.SignificantDigits, "Log(1E5, 1E4, 2) returned more digits than asked for");
		Assert.AreEqual(Parse("1.3"), twoDigits, "Log(1E5, 1E4, 2) is wrong");

		Assert.AreEqual(Parse("1.25"), PreciseNumber.Log(Parse("1E5"), Parse("1E4"), 3), "Log(1E5, 1E4, 3) is wrong");
		Assert.AreEqual(Parse("1.8"), PreciseNumber.Log(Parse("1E7"), Parse("1E4"), 2), "Log(1E7, 1E4, 2) is wrong");
	}

	[TestMethod]
	public void TestDividedLogarithmsNeverReturnMoreDigitsThanAskedFor()
	{
		// Log2, Log2P1 and Log10P1 finish with the same division as a logarithm in a chosen base, so
		// they share its rule: the result is rounded to the request whether or not the quotient
		// terminates.
		for (int digits = 1; digits <= 4; digits++)
		{
			for (int i = 1; i <= 64; i++)
			{
				PreciseNumber x = Parse(i.ToString(CultureInfo.InvariantCulture));
				Assert.IsLessThanOrEqualTo(digits, PreciseNumber.Log2(x, digits).SignificantDigits, $"Log2({i}, {digits}) returned more digits than asked for");
				Assert.IsLessThanOrEqualTo(digits, PreciseNumber.Log2P1(x, digits).SignificantDigits, $"Log2P1({i}, {digits}) returned more digits than asked for");
				Assert.IsLessThanOrEqualTo(digits, PreciseNumber.Log10P1(x, digits).SignificantDigits, $"Log10P1({i}, {digits}) returned more digits than asked for");
				Assert.IsLessThanOrEqualTo(digits, PreciseNumber.Log(x, Parse("1E4"), digits).SignificantDigits, $"Log({i}, 1E4, {digits}) returned more digits than asked for");
			}
		}
	}

	[TestMethod]
	public void TestPrecisionFollowsTheWiderOperandRatherThanDouble()
	{
		// A fifty-digit answer is the point. A double round trip caps at about seventeen, so this
		// counts digits rather than comparing them.
		PreciseNumber result = PreciseNumber.Log(Parse("1.234567890123456789012345678901234567890123456789"), 50);

		Assert.AreEqual(50, result.SignificantDigits, "Log did not produce the digits it was asked for");
		Assert.AreEqual(50, PreciseNumber.Exp(Parse("1.5"), 50).SignificantDigits, "Exp did not produce the digits it was asked for");
	}

	[TestMethod]
	public void TestExponentialRejectsAnArgumentItCannotRepresent() =>
		Assert.ThrowsExactly<OverflowException>(() => PreciseNumber.Exp(Parse("1E30")));
}
