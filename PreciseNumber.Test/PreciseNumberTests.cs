// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Globalization;
using System.Numerics;

[TestClass]
public class PreciseNumberTests
{
	[TestMethod]
	public void TestZeroCheck()
	{
		PreciseNumber zero = 0.ToPreciseNumber();
		Assert.IsTrue(PreciseNumber.IsZero(zero), "Zero should be identified as zero");
	}

	[TestMethod]
	public void TestOneCheck()
	{
		PreciseNumber one = 1.ToPreciseNumber();
		Assert.AreEqual(PreciseNumber.One, one);
	}

	[TestMethod]
	public void TestNegativeOneCheck()
	{
		PreciseNumber negativeOne = (-1).ToPreciseNumber();
		Assert.AreEqual(PreciseNumber.NegativeOne, negativeOne);
	}

	[TestMethod]
	public void TestAbs()
	{
		PreciseNumber negative = PreciseNumber.CreateFromComponents(2, new BigInteger(-12345));
		PreciseNumber positive = PreciseNumber.Abs(negative);
		Assert.AreEqual(PreciseNumber.CreateFromComponents(2, new BigInteger(12345)), positive);
	}

	[TestMethod]
	public void TestMax()
	{
		PreciseNumber left = PreciseNumber.CreateFromComponents(2, new BigInteger(200));
		PreciseNumber right = PreciseNumber.CreateFromComponents(1, new BigInteger(50));
		PreciseNumber result = PreciseNumber.Max(left, right);
		Assert.AreEqual(left, result);
	}

	[TestMethod]
	public void TestMin()
	{
		PreciseNumber left = PreciseNumber.CreateFromComponents(2, new BigInteger(200));
		PreciseNumber right = PreciseNumber.CreateFromComponents(1, new BigInteger(50));
		PreciseNumber result = PreciseNumber.Min(left, right);
		Assert.AreEqual(right, result);
	}

	[TestMethod]
	public void TestRound()
	{
		PreciseNumber value = 123.456.ToPreciseNumber();
		PreciseNumber result = value.Round(2);
		PreciseNumber expected = 123.46.ToPreciseNumber();
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestClamp()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(5));
		PreciseNumber min = PreciseNumber.CreateFromComponents(0, new BigInteger(3));
		PreciseNumber max = PreciseNumber.CreateFromComponents(0, new BigInteger(7));
		PreciseNumber result = PreciseNumber.Clamp(value, min, max);
		Assert.AreEqual(value, result);
	}

	[TestMethod]
	public void TestClampLower()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(2));
		PreciseNumber min = PreciseNumber.CreateFromComponents(0, new BigInteger(3));
		PreciseNumber max = PreciseNumber.CreateFromComponents(0, new BigInteger(7));
		PreciseNumber result = PreciseNumber.Clamp(value, min, max);
		Assert.AreEqual(min, result);
	}

	[TestMethod]
	public void TestClampThrowsWhenMinIsGreaterThanMax()
	{
		PreciseNumber min = 3.ToPreciseNumber();
		PreciseNumber max = 1.ToPreciseNumber();

		// Every value, inside or outside the inverted range, is a caller bug, as it is for Math.Clamp.
		Assert.ThrowsExactly<ArgumentException>(() => PreciseNumber.Clamp(2.ToPreciseNumber(), min, max));
		Assert.ThrowsExactly<ArgumentException>(() => PreciseNumber.Clamp(5.ToPreciseNumber(), min, max));
		Assert.ThrowsExactly<ArgumentException>(() => 2.ToPreciseNumber().Clamp(3, 1));
	}

	[TestMethod]
	public void TestClampAcceptsEqualBounds()
	{
		PreciseNumber bound = 3.ToPreciseNumber();
		Assert.AreEqual(bound, PreciseNumber.Clamp(7.ToPreciseNumber(), bound, bound));
	}

	[TestMethod]
	public void TestClampUpper()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(8));
		PreciseNumber min = PreciseNumber.CreateFromComponents(0, new BigInteger(3));
		PreciseNumber max = PreciseNumber.CreateFromComponents(0, new BigInteger(7));
		PreciseNumber result = PreciseNumber.Clamp(value, min, max);
		Assert.AreEqual(max, result);
	}

	[TestMethod]
	public void TestSquared()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(3));
		PreciseNumber result = value.Squared();
		PreciseNumber expected = PreciseNumber.CreateFromComponents(0, new BigInteger(9));
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestCubed()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(2));
		PreciseNumber result = value.Cubed();
		PreciseNumber expected = PreciseNumber.CreateFromComponents(0, new BigInteger(8));
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestNegate()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(10));
		PreciseNumber result = -value;
		PreciseNumber expected = PreciseNumber.CreateFromComponents(0, new BigInteger(-10));
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestSignificantDigits()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(0, new BigInteger(12345));
		Assert.AreEqual(5, value.SignificantDigits);
	}

	[TestMethod]
	public void TestCountDecimalDigits()
	{
		PreciseNumber value = PreciseNumber.CreateFromComponents(-3, new BigInteger(123));
		Assert.AreEqual(3, value.CountDecimalDigits());
	}

	[TestMethod]
	public void TestAddWithCommonizedExponent()
	{
		PreciseNumber left = 1000.ToPreciseNumber();
		PreciseNumber right = 5.ToPreciseNumber();
		PreciseNumber result = left + right;
		PreciseNumber expected = 1005.ToPreciseNumber();
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestSubtractWithCommonizedExponent()
	{
		PreciseNumber left = 1000.ToPreciseNumber();
		PreciseNumber right = 5.ToPreciseNumber();
		PreciseNumber result = left - right;
		PreciseNumber expected = 995.ToPreciseNumber();
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestMultiplyWithCommonizedExponent()
	{
		PreciseNumber left = 2000.ToPreciseNumber();
		PreciseNumber right = 30.ToPreciseNumber();
		PreciseNumber result = left * right;
		PreciseNumber expected = 60000.ToPreciseNumber();
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestDivideWithCommonizedExponent()
	{
		PreciseNumber left = 20000.ToPreciseNumber();
		PreciseNumber right = 40.ToPreciseNumber();
		PreciseNumber result = left / right;
		PreciseNumber expected = 500.ToPreciseNumber();
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.AreEqual(0, zero.Significand);
		Assert.AreEqual(0, zero.Exponent);
	}

	[TestMethod]
	public void TestOne()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.AreEqual(1, one.Significand);
		Assert.AreEqual(0, one.Exponent);
	}

	[TestMethod]
	public void TestNegativeOne()
	{
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		Assert.AreEqual(-1, negativeOne.Significand);
		Assert.AreEqual(0, negativeOne.Exponent);
	}

	[TestMethod]
	public void TestAdd()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one + one;
		Assert.AreEqual(2.ToPreciseNumber(), result);
	}

	[TestMethod]
	public void TestSubtract()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one - one;
		Assert.AreEqual(PreciseNumber.Zero, result);
	}

	[TestMethod]
	public void TestMultiply()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one * one;
		Assert.AreEqual(PreciseNumber.One, result);
	}

	[TestMethod]
	public void TestDivide()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one / one;
		Assert.AreEqual(PreciseNumber.One, result);
	}

	[TestMethod]
	public void TestToString()
	{
		PreciseNumber number = 0.0123.ToPreciseNumber();
		string str = number.ToString();
		Assert.AreEqual("0.0123", str);
	}

	[TestMethod]
	public void TestEquals()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(one.Equals(PreciseNumber.One), "One should equal PreciseNumber.One");
		Assert.IsFalse(one.Equals(PreciseNumber.Zero), "One should not equal PreciseNumber.Zero");
	}

	[TestMethod]
	public void TestCompareTo()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsGreaterThan(0, one.CompareTo(zero), "One should compare greater than zero");
		Assert.IsLessThan(0, zero.CompareTo(one), "Zero should compare less than one");
		Assert.AreEqual(0, one.CompareTo(PreciseNumber.One));
		Assert.IsGreaterThan(0, one.CompareTo(null), "One should compare greater than null");
	}

	// Tests for comparison operators
	[TestMethod]
	public void TestGreaterThan()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsTrue(one > zero, "One should be greater than zero");
		Assert.IsFalse(zero > one, "Zero should not be greater than one");
	}

	[TestMethod]
	public void TestGreaterThanOrEqual()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsTrue(one >= zero, "One should be greater than or equal to zero");
		Assert.IsTrue(one >= PreciseNumber.One, "One should be greater than or equal to one");
		Assert.IsFalse(zero >= one, "Zero should not be greater than or equal to one");
	}

	[TestMethod]
	public void TestLessThan()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsTrue(zero < one, "Zero should be less than one");
		Assert.IsFalse(one < zero, "One should not be less than zero");
	}

	[TestMethod]
	public void TestLessThanOrEqual()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsTrue(zero <= one, "Zero should be less than or equal to one");
		Assert.IsTrue(one <= PreciseNumber.One, "One should be less than or equal to one");
		Assert.IsFalse(one <= zero, "One should not be less than or equal to zero");
	}

	[TestMethod]
	public void TestEquality()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber anotherOne = 1.ToPreciseNumber();
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.AreEqual(anotherOne, one);
		Assert.AreNotEqual(zero, one);
	}

	[TestMethod]
	public void TestInequality()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber anotherOne = 1.ToPreciseNumber();
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.AreNotEqual(zero, one);
		Assert.AreEqual(anotherOne, one);
	}

	[TestMethod]
	public void TestModulus()
	{
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.One % PreciseNumber.One);
		Assert.AreEqual(PreciseNumber.Zero, 5.ToPreciseNumber() % 5.ToPreciseNumber());
		Assert.AreEqual(PreciseNumber.Zero, 6.ToPreciseNumber() % 2.ToPreciseNumber());
		Assert.AreEqual(PreciseNumber.One, 7.ToPreciseNumber() % 2.ToPreciseNumber());
	}

	[TestMethod]
	public void TestDecrement()
	{
		PreciseNumber accumulator = 6.ToPreciseNumber();
		for (int i = 0; i < 3; ++i)
		{
			--accumulator;
		}

		Assert.AreEqual(3.ToPreciseNumber(), accumulator);
	}

	[TestMethod]
	public void TestIncrement()
	{
		PreciseNumber accumulator = PreciseNumber.Zero;
		for (int i = 0; i < 3; ++i)
		{
			++accumulator;
		}

		Assert.AreEqual(3.ToPreciseNumber(), accumulator);
	}

	// Test for unary + operator
	[TestMethod]
	public void TestUnaryPlus()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = +one;
		Assert.AreEqual(PreciseNumber.One, result);
	}

	// Test for static Max method
	[TestMethod]
	public void TestStaticMax()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber result = PreciseNumber.Max(one, zero);
		Assert.AreEqual(one, result);
	}

	// Test for static Min method
	[TestMethod]
	public void TestStaticMin()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber result = PreciseNumber.Min(one, zero);
		Assert.AreEqual(zero, result);
	}

	// Test for static Clamp method
	[TestMethod]
	public void TestStaticClamp()
	{
		PreciseNumber value = 5.ToPreciseNumber();
		PreciseNumber min = 3.ToPreciseNumber();
		PreciseNumber max = 7.ToPreciseNumber();

		PreciseNumber result = PreciseNumber.Clamp(value, min, max);
		Assert.AreEqual(value, result);

		result = PreciseNumber.Clamp(2.ToPreciseNumber(), min, max);
		Assert.AreEqual(min, result);

		result = PreciseNumber.Clamp(8.ToPreciseNumber(), min, max);
		Assert.AreEqual(max, result);
	}

	// Test for static Round method
	[TestMethod]
	public void TestStaticRound()
	{
		PreciseNumber number = 1.2345.ToPreciseNumber();
		PreciseNumber result = PreciseNumber.Round(number, 2);

		// The dropped digits are 45, below half of 100, so this rounds down.
		Assert.AreEqual(1.23.ToPreciseNumber(), result);
	}

	[TestMethod]
	public void TestTryConvertFromChecked()
	{
		Assert.IsTrue(PreciseNumber.TryConvertFromChecked(42, out PreciseNumber result), "int should be a supported source");
		Assert.AreEqual(42.ToPreciseNumber(), result);
	}

	[TestMethod]
	public void TestTryConvertFromSaturating()
	{
		Assert.IsTrue(PreciseNumber.TryConvertFromSaturating(2.5, out PreciseNumber result), "double should be a supported source");
		Assert.AreEqual(2.5.ToPreciseNumber(), result);
	}

	[TestMethod]
	public void TestTryConvertFromTruncating()
	{
		Assert.IsTrue(PreciseNumber.TryConvertFromTruncating(2.5m, out PreciseNumber result), "decimal should be a supported source");
		Assert.AreEqual(2.5m.ToPreciseNumber(), result);
	}

	[TestMethod]
	public void TestTryConvertToChecked()
	{
		Assert.IsTrue(PreciseNumber.TryConvertToChecked(PreciseNumber.One, out int result), "int should be a supported destination");
		Assert.AreEqual(1, result);
	}

	[TestMethod]
	public void TestTryConvertToSaturating()
	{
		Assert.IsTrue(PreciseNumber.TryConvertToSaturating(PreciseNumber.One, out double result), "double should be a supported destination");
		Assert.AreEqual(1.0, result);
	}

	[TestMethod]
	public void TestTryConvertToTruncating()
	{
		Assert.IsTrue(PreciseNumber.TryConvertToTruncating(PreciseNumber.One, out PreciseNumber result), "PreciseNumber should convert to itself");
		Assert.AreEqual(PreciseNumber.One, result);
	}

	[TestMethod]
	public void TestIsCanonical()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsCanonical(one), "One should be canonical");
	}

	[TestMethod]
	public void TestIsComplexNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsComplexNumber(one), "One should not be a complex number");
	}

	[TestMethod]
	public void TestIsEvenInteger()
	{
		PreciseNumber two = 2.ToPreciseNumber();
		Assert.IsTrue(PreciseNumber.IsEvenInteger(two), "Two should be an even integer");

		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsEvenInteger(one), "One should not be an even integer");
	}

	[TestMethod]
	public void TestIsFinite()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsFinite(one), "One should be finite");
	}

	[TestMethod]
	public void TestIsImaginaryNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsImaginaryNumber(one), "One should not be an imaginary number");
	}

	[TestMethod]
	public void TestIsInfinity()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsInfinity(one), "One should not be infinity");
	}

	[TestMethod]
	public void TestIsInteger()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsInteger(one), "One should be an integer");
	}

	[TestMethod]
	public void TestIsNaN()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsNaN(one), "One should not be NaN");
	}

	[TestMethod]
	public void TestIsNegative()
	{
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		Assert.IsTrue(PreciseNumber.IsNegative(negativeOne), "Negative one should be negative");

		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsNegative(one), "One should not be negative");
	}

	[TestMethod]
	public void TestIsNegativeInfinity()
	{
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		Assert.IsFalse(PreciseNumber.IsNegativeInfinity(negativeOne), "Negative one should not be negative infinity");
	}

	[TestMethod]
	public void TestIsNormal()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsNormal(one), "One should be a normal number");
	}

	// Zero is not normal on any built-in numeric type, so generic math that guards a division or a
	// logarithm with IsNormal must see PreciseNumber zero the same way.

	[TestMethod]
	public void TestZeroIsNotNormal()
	{
		Assert.IsFalse(PreciseNumber.IsNormal(PreciseNumber.Zero), "Zero should not be a normal number");
		Assert.IsFalse(PreciseNumber.IsNormal(default), "default should not be a normal number");
	}

	[TestMethod]
	[DataRow(1)]
	[DataRow(-1)]
	[DataRow(10)]
	[DataRow(-12345)]
	public void TestNonZeroIntegerIsNormal(int value) =>
		Assert.IsTrue(PreciseNumber.IsNormal(value.ToPreciseNumber()), $"{value} should be a normal number");

	[TestMethod]
	[DataRow(0.001)]
	[DataRow(-2.5e-300)]
	[DataRow(1.5e300)]
	public void TestNonZeroFractionIsNormal(double value) =>
		Assert.IsTrue(PreciseNumber.IsNormal(value.ToPreciseNumber()), $"{value} should be a normal number");

	[TestMethod]
	public void TestIsOddInteger()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsOddInteger(one), "One should be an odd integer");

		PreciseNumber two = 2.ToPreciseNumber();
		Assert.IsFalse(PreciseNumber.IsOddInteger(two), "Two should not be an odd integer");
	}

	// Trailing zeros are stored in the exponent, so 10 is significand 1 at exponent 1. The parity
	// checks used to read only the significand, which made every multiple of 10 look odd.

	[TestMethod]
	[DataRow(10)]
	[DataRow(100)]
	[DataRow(30)]
	[DataRow(-20)]
	[DataRow(1000000)]
	public void TestIsEvenIntegerForMultiplesOfTen(int value)
	{
		PreciseNumber number = value.ToPreciseNumber();
		Assert.IsTrue(PreciseNumber.IsEvenInteger(number), $"{value} should be an even integer");
		Assert.IsFalse(PreciseNumber.IsOddInteger(number), $"{value} should not be an odd integer");
	}

	[TestMethod]
	public void TestParityOfASumWithTrailingZero()
	{
		PreciseNumber sum = 7.ToPreciseNumber() + 3.ToPreciseNumber();
		Assert.IsTrue(PreciseNumber.IsEvenInteger(sum), "7 + 3 should be an even integer");
		Assert.IsFalse(PreciseNumber.IsOddInteger(sum), "7 + 3 should not be an odd integer");
	}

	[TestMethod]
	[DataRow(1)]
	[DataRow(-3)]
	[DataRow(21)]
	[DataRow(1001)]
	public void TestIsOddIntegerForOddValues(int value)
	{
		PreciseNumber number = value.ToPreciseNumber();
		Assert.IsTrue(PreciseNumber.IsOddInteger(number), $"{value} should be an odd integer");
		Assert.IsFalse(PreciseNumber.IsEvenInteger(number), $"{value} should not be an even integer");
	}

	[TestMethod]
	public void TestIsPositive()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsPositive(one), "One should be positive");

		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		Assert.IsFalse(PreciseNumber.IsPositive(negativeOne), "Negative one should not be positive");
	}

	[TestMethod]
	public void TestIsPositiveInfinity()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsPositiveInfinity(one), "One should not be positive infinity");
	}

	[TestMethod]
	public void TestIsRealNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsTrue(PreciseNumber.IsRealNumber(one), "One should be a real number");
	}

	[TestMethod]
	public void TestIsSubnormal()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsSubnormal(one), "One should not be subnormal");
	}

	[TestMethod]
	[DataRow(0)]
	[DataRow(1)]
	[DataRow(-7)]
	[DataRow(1e-300)]
	[DataRow(-1e300)]
	public void TestNothingIsSubnormal(double value) =>
		Assert.IsFalse(PreciseNumber.IsSubnormal(value.ToPreciseNumber()), $"{value} should not be subnormal");

	[TestMethod]
	public void TestIsZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsTrue(PreciseNumber.IsZero(zero), "Zero should be identified as zero");

		PreciseNumber one = PreciseNumber.One;
		Assert.IsFalse(PreciseNumber.IsZero(one), "One should not be identified as zero");
	}

	[TestMethod]
	public void TestStaticMaxMagnitude()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		PreciseNumber result = PreciseNumber.MaxMagnitude(one, negativeOne);
		Assert.AreEqual(one, result);
	}

	[TestMethod]
	public void TestStaticMaxMagnitudeNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		PreciseNumber result = PreciseNumber.MaxMagnitudeNumber(one, negativeOne);
		Assert.AreEqual(one, result);
	}

	[TestMethod]
	public void TestStaticMinMagnitude()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		PreciseNumber result = PreciseNumber.MinMagnitude(one, negativeOne);
		Assert.AreEqual(negativeOne, result);
	}

	[TestMethod]
	public void TestStaticMinMagnitudeNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;
		PreciseNumber result = PreciseNumber.MinMagnitudeNumber(one, negativeOne);
		Assert.AreEqual(negativeOne, result);
	}

	[TestMethod]
	[DataRow(-2, 2)]
	[DataRow(2, -2)]
	public void TestMagnitudeTiesFollowInt(int x, int y)
	{
		PreciseNumber px = x.ToPreciseNumber();
		PreciseNumber py = y.ToPreciseNumber();

		Assert.AreEqual(int.MaxMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MaxMagnitude(px, py));
		Assert.AreEqual(int.MaxMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MaxMagnitudeNumber(px, py));
		Assert.AreEqual(int.MinMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MinMagnitude(px, py));
		Assert.AreEqual(int.MinMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MinMagnitudeNumber(px, py));
	}

	[TestMethod]
	[DataRow(-3, 2)]
	[DataRow(2, -3)]
	[DataRow(3, -2)]
	[DataRow(-2, 3)]
	public void TestMagnitudeWithoutATiePicksByAbsoluteValue(int x, int y)
	{
		PreciseNumber px = x.ToPreciseNumber();
		PreciseNumber py = y.ToPreciseNumber();

		Assert.AreEqual(int.MaxMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MaxMagnitude(px, py));
		Assert.AreEqual(int.MinMagnitude(x, y).ToPreciseNumber(), PreciseNumber.MinMagnitude(px, py));
	}

	[TestMethod]
	public void TestCompareToObject()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		object oneObject = PreciseNumber.One;
		object zeroObject = PreciseNumber.Zero;
		object intObject = 1;
		Assert.AreEqual(0, one.CompareTo(oneObject));
		Assert.IsGreaterThan(0, one.CompareTo(zeroObject), "One should compare greater than zero object");
		Assert.IsLessThan(0, zero.CompareTo(oneObject), "Zero should compare less than one object");
		Assert.ThrowsExactly<NotSupportedException>(() => one.CompareTo(intObject));
	}

	[TestMethod]
	public void TestCompareToPreciseNumber()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber anotherOne = PreciseNumber.One;

		Assert.IsGreaterThan(0, one.CompareTo(zero), "One should compare greater than zero");
		Assert.IsLessThan(0, zero.CompareTo(one), "Zero should compare less than one");
		Assert.AreEqual(0, one.CompareTo(anotherOne));
	}

	[TestMethod]
	public void TestCompareToINumber()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber anotherOne = PreciseNumber.One;

		Assert.IsGreaterThan(0, one.CompareTo<PreciseNumber>(zero), "One should compare greater than zero using generic CompareTo");
		Assert.IsLessThan(0, zero.CompareTo<PreciseNumber>(one), "Zero should compare less than one using generic CompareTo");
		Assert.AreEqual(0, one.CompareTo<PreciseNumber>(anotherOne));

		Assert.IsGreaterThan(0, one.CompareTo(0), "One should compare greater than integer 0");
		Assert.IsLessThan(0, zero.CompareTo(1), "Zero should compare less than integer 1");
		Assert.AreEqual(0, one.CompareTo(1));

		Assert.IsGreaterThan(0, one.CompareTo(0.0), "One should compare greater than double 0.0");
		Assert.IsLessThan(0, zero.CompareTo(1.0), "Zero should compare less than double 1.0");
		Assert.AreEqual(0, one.CompareTo(1.0));
	}

	[TestMethod]
	public void TestConstructorPositiveNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 123);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(2, number.Exponent);
		Assert.AreEqual(3, number.SignificantDigits);
	}

	[TestMethod]
	public void TestConstructorNegativeNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, -123);
		Assert.AreEqual(-123, number.Significand);
		Assert.AreEqual(2, number.Exponent);
		Assert.AreEqual(3, number.SignificantDigits);
	}

	[TestMethod]
	public void TestConstructorZero()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 0);
		Assert.AreEqual(0, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(0, number.SignificantDigits);
	}

	[TestMethod]
	public void TestConstructorSanitizeTrue()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 12300, true);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(4, number.Exponent);
		Assert.AreEqual(3, number.SignificantDigits);
	}

	[TestMethod]
	public void TestConstructorSanitizeFalse()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 12300, false);
		Assert.AreEqual(12300, number.Significand);
		Assert.AreEqual(2, number.Exponent);
		Assert.AreEqual(5, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointPositiveNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromFloatingPoint(123000.45);
		Assert.AreEqual(12300045, number.Significand);
		Assert.AreEqual(-2, number.Exponent);
		Assert.AreEqual(8, number.SignificantDigits);

		Half input = (Half)1000.0;
		number = PreciseNumber.CreateFromFloatingPoint(input);
		Assert.AreEqual(1, number.Significand);
		Assert.AreEqual(3, number.Exponent);
		Assert.AreEqual(1, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointNegativeNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromFloatingPoint(-123000.45);
		Assert.AreEqual(-12300045, number.Significand);
		Assert.AreEqual(-2, number.Exponent);
		Assert.AreEqual(8, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointOne()
	{
		PreciseNumber number = PreciseNumber.CreateFromFloatingPoint(1.0);
		Assert.AreEqual(1, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(1, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointNegativeOne()
	{
		PreciseNumber number = PreciseNumber.CreateFromFloatingPoint(-1.0);
		Assert.AreEqual(-1, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(1, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointZero()
	{
		PreciseNumber number = PreciseNumber.CreateFromFloatingPoint(0000.0);
		Assert.AreEqual(0, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(0, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromIntegerPositiveNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromInteger(123000);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(3, number.Exponent);
		Assert.AreEqual(3, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromIntegerNegativeNumber()
	{
		PreciseNumber number = PreciseNumber.CreateFromInteger(-123000);
		Assert.AreEqual(-123, number.Significand);
		Assert.AreEqual(3, number.Exponent);
		Assert.AreEqual(3, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromIntegerOne()
	{
		PreciseNumber number = PreciseNumber.CreateFromInteger(1);
		Assert.AreEqual(1, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(1, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromIntegerNegativeOne()
	{
		PreciseNumber number = PreciseNumber.CreateFromInteger(-1);
		Assert.AreEqual(-1, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(1, number.SignificantDigits);
	}

	[TestMethod]
	public void TestCreateFromIntegerZero()
	{
		PreciseNumber number = PreciseNumber.CreateFromInteger(0000);
		Assert.AreEqual(0, number.Significand);
		Assert.AreEqual(0, number.Exponent);
		Assert.AreEqual(0, number.SignificantDigits);
	}

	[TestMethod]
	public void TestMaximumBigInteger()
	{
		BigInteger maxBigInt = BigInteger.Parse("79228162514264337593543950335"); // Decimal.MaxValue
		PreciseNumber number = PreciseNumber.CreateFromComponents(0, maxBigInt);
		Assert.AreEqual(maxBigInt, number.Significand);
	}

	[TestMethod]
	public void TestMinimumBigInteger()
	{
		BigInteger minBigInt = BigInteger.Parse("-79228162514264337593543950335"); // Decimal.MinValue
		PreciseNumber number = PreciseNumber.CreateFromComponents(0, minBigInt);
		Assert.AreEqual(minBigInt, number.Significand);
	}

	[TestMethod]
	public void TestNegativeExponent()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-5, 12345);
		Assert.AreEqual(12345, number.Significand);
		Assert.AreEqual(-5, number.Exponent);
	}

	[TestMethod]
	public void TestTrailingZerosBoundary()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 123000, true);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(5, number.Exponent);
	}

	[TestMethod]
	public void TestToStringWithFormat()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 12345);
		string str = number.ToString("G");
		Assert.AreEqual("1234500", str);
	}

	[TestMethod]
	public void TestToStringWithDifferentCultureThrows()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.ThrowsExactly<CultureNotFoundException>(() => number.ToString(CultureInfo.GetCultureInfo("fr-FR")));
	}

	[TestMethod]
	public void TestToStringWithInvariantCulture()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		string str = number.ToString(CultureInfo.InvariantCulture);
		Assert.AreEqual("123.45", str);
	}

	[TestMethod]
	public void TestAdditionWithLargeNumbers()
	{
		PreciseNumber largeNum1 = PreciseNumber.CreateFromInteger(BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNum2 = PreciseNumber.CreateFromInteger(BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber result = largeNum1 + largeNum2;
		Assert.AreEqual(BigInteger.Parse("15845632502852867518708790067"), result.Significand);
		Assert.AreEqual(1, result.Exponent);
	}

	[TestMethod]
	public void TestSubtractionWithLargeNumbers()
	{
		PreciseNumber largeNum1 = PreciseNumber.CreateFromInteger(BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNum2 = PreciseNumber.CreateFromInteger(BigInteger.Parse("39228162514264337593543950335"));
		PreciseNumber result = largeNum1 - largeNum2;
		Assert.AreEqual(4, result.Significand);
		Assert.AreEqual(28, result.Exponent);
	}

	[TestMethod]
	public void TestMultiplicationWithSmallNumbers()
	{
		PreciseNumber smallNum1 = PreciseNumber.CreateFromFloatingPoint(0.00001);
		PreciseNumber smallNum2 = PreciseNumber.CreateFromFloatingPoint(0.00002);
		PreciseNumber result = smallNum1 * smallNum2;
		Assert.AreEqual(2, result.Significand);
		Assert.AreEqual(-10, result.Exponent);
	}

	[TestMethod]
	public void TestDivisionWithSmallNumbers()
	{
		PreciseNumber smallNum1 = PreciseNumber.CreateFromFloatingPoint(0.00002);
		PreciseNumber smallNum2 = PreciseNumber.CreateFromFloatingPoint(0.00001);
		PreciseNumber result = smallNum1 / smallNum2;
		Assert.AreEqual(2, result.Significand);
		Assert.AreEqual(0, result.Exponent);
	}

	[TestMethod]
	public void TestRadix()
	{
		// The type stores significand × 10^exponent, so like decimal it is base 10.
		Assert.AreEqual(10, PreciseNumber.Radix);
	}

	[TestMethod]
	public void TestAdditiveIdentity()
	{
		PreciseNumber additiveIdentity = PreciseNumber.AdditiveIdentity;
		Assert.AreEqual(PreciseNumber.Zero, additiveIdentity);
	}

	[TestMethod]
	public void TestMultiplicativeIdentity()
	{
		PreciseNumber multiplicativeIdentity = PreciseNumber.MultiplicativeIdentity;
		Assert.AreEqual(PreciseNumber.One, multiplicativeIdentity);
	}

	[TestMethod]
	public void TestCreateRepeatingDigits()
	{
		BigInteger result = PreciseNumber.CreateRepeatingDigits(5, 3);
		Assert.AreEqual(new BigInteger(555), result);

		result = PreciseNumber.CreateRepeatingDigits(7, 0);
		Assert.AreEqual(new BigInteger(0), result);
	}

	[TestMethod]
	public void TestHasInfinitePrecision()
	{
		PreciseNumber number = PreciseNumber.One;
		Assert.IsTrue(number.HasInfinitePrecision, "One should have infinite precision");

		number = PreciseNumber.CreateFromComponents(0, new BigInteger(2));
		Assert.IsFalse(number.HasInfinitePrecision, "Two should not have infinite precision");
	}

	[TestMethod]
	public void TestLowestDecimalDigits()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(-2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(-3, 678);
		long result = PreciseNumber.LowestDecimalDigits(number1, number2);
		Assert.AreEqual(2L, result);
	}

	[TestMethod]
	public void TestLowestSignificantDigits()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		int result = PreciseNumber.LowestSignificantDigits(number1, number2);
		Assert.AreEqual(3, result);
	}

	[TestMethod]
	public void TestReduceSignificance()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber result = number.ReduceSignificance(3);

		// The dropped digits are 45, below half of 100, so this rounds down.
		Assert.AreEqual(123, result.Significand);
		Assert.AreEqual(2, result.Exponent);
		Assert.AreEqual(number, number.ReduceSignificance(5));
	}

	// A precision below one has no meaning, and used to return a wrong number rather than fail:
	// 5 reduced to zero digits came back as 10, and to minus one digit as 0.

	[TestMethod]
	[DataRow(0)]
	[DataRow(-1)]
	[DataRow(int.MinValue)]
	public void TestReduceSignificanceRejectsAPrecisionBelowOne(int significantDigits)
	{
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => 5.ToPreciseNumber().ReduceSignificance(significantDigits));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Pi.ReduceSignificance(significantDigits));
	}

	[TestMethod]
	public void TestReduceSignificanceThrowsWhenTheExponentLeavesTheIntRange()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(int.MaxValue - 1, 12345);
		Assert.ThrowsExactly<OverflowException>(() => number.ReduceSignificance(3));
	}

	[TestMethod]
	public void TestReduceSignificanceRoundsHalfAwayFromZeroOnTheDroppedDigits()
	{
		static PreciseNumber P(string text) => PreciseNumber.Parse(text, CultureInfo.InvariantCulture);

		(string Input, int Digits, string Expected)[] cases =
		[
			("123.456", 3, "123"),
			("123.5", 3, "124"),
			("123.449", 3, "123"),
			("123.4999999", 3, "123"),
			("123.5000001", 3, "124"),
			("999.5", 3, "1000"),
			("-123.456", 3, "-123"),
			("-123.5", 3, "-124"),
			("-123.449", 3, "-123"),
			("-999.96", 3, "-1000"),

			// One dropped digit, where the old rounding was already right.
			("123.45", 4, "123.5"),
			("123.44", 4, "123.4"),
			("-123.45", 4, "-123.5"),
		];

		foreach ((string input, int digits, string expected) in cases)
		{
			Assert.AreEqual(P(expected), P(input).ReduceSignificance(digits), $"{input} to {digits} significant digits");
		}
	}

	[TestMethod]
	public void TestRoundRoundsHalfAwayFromZeroOnTheDroppedDigits()
	{
		static PreciseNumber P(string text) => PreciseNumber.Parse(text, CultureInfo.InvariantCulture);

		(string Input, int Decimals, string Expected)[] cases =
		[
			("1.2345", 2, "1.23"),
			("1.235", 2, "1.24"),
			("1.2349", 2, "1.23"),
			("1.2349999", 2, "1.23"),
			("1.2350001", 2, "1.24"),
			("9.995", 2, "10"),
			("0.0049", 2, "0"),
			("0.005", 2, "0.01"),
			("-1.2345", 2, "-1.23"),
			("-1.235", 2, "-1.24"),
			("-1.2349", 2, "-1.23"),

			// One dropped digit, where the old rounding was already right.
			("1.234", 2, "1.23"),
			("1.225", 2, "1.23"),
			("-1.225", 2, "-1.23"),
		];

		foreach ((string input, int decimals, string expected) in cases)
		{
			Assert.AreEqual(P(expected), P(input).Round(decimals), $"{input} to {decimals} decimal places");
		}
	}

	[TestMethod]
	public void TestRoundToNegativeDecimalsDoesNotDependOnHowTheValueIsStored()
	{
		static PreciseNumber P(string text) => PreciseNumber.Parse(text, CultureInfo.InvariantCulture);

		// Integers are stored with trailing zeros moved into a positive exponent, so "1230" is 123 at
		// exponent 1. Rounding used to derive the dropped digits from the decimal places alone, which
		// only worked when the value had a fractional part.
		(string Input, int Decimals, string Expected)[] cases =
		[
			("1234.5", -2, "1200"),
			("1234", -2, "1200"),
			("1230", -2, "1200"),
			("1250", -2, "1300"),
			("1500", -3, "2000"),
			("-1500", -3, "-2000"),
			("1499", -3, "1000"),
			("400", -3, "0"),
			("1200", -2, "1200"),
			("1234", 0, "1234"),
			("1230", 2, "1230"),
			("7", -1, "10"),
		];

		foreach ((string input, int decimals, string expected) in cases)
		{
			Assert.AreEqual(P(expected), P(input).Round(decimals), $"{input} to {decimals} decimal places");
			Assert.AreEqual(P(expected), PreciseNumber.Round(P(input), decimals), $"static Round of {input} to {decimals} decimal places");
		}
	}

	[TestMethod]
	public void TestMakeCommonizedAndGetExponent()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(1, 123);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(3, 456);
		(PreciseNumber common1, PreciseNumber common2, int result) = PreciseNumber.MakeCommonizedWithExponent(number1, number2);
		Assert.AreEqual(1, result);
		Assert.AreEqual(123, common1.Significand);
		Assert.AreEqual(45600, common2.Significand);
	}

	[TestMethod]
	public void TestAbsStatic()
	{
		PreciseNumber negative = PreciseNumber.NegativeOne;
		PreciseNumber result = PreciseNumber.Abs(negative);
		Assert.AreEqual(PreciseNumber.One, result);
	}

	[TestMethod]
	public void TestOperatorNegate()
	{
		PreciseNumber number = PreciseNumber.One;
		PreciseNumber result = -number;
		Assert.AreEqual(PreciseNumber.NegativeOne, result);
	}

	[TestMethod]
	public void TestOperatorAdd()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(-2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(-3, 678);
		PreciseNumber result = number1 + number2;
		Assert.AreEqual(124128, result.Significand);
		Assert.AreEqual(-3, result.Exponent);
	}

	[TestMethod]
	public void TestOperatorSubtract()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(-2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(-3, 678);
		PreciseNumber result = number1 - number2;
		Assert.AreEqual(122772, result.Significand);
		Assert.AreEqual(-3, result.Exponent);
	}

	[TestMethod]
	public void TestOperatorMultiply()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(-2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(-3, 678);
		PreciseNumber result = number1 * number2;
		Assert.AreEqual(836991, result.Significand);
		Assert.AreEqual(-4, result.Exponent);
	}

	[TestMethod]
	public void TestOperatorDivide()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(-2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(-3, 678);
		PreciseNumber result = number1 / number2;
		// 123.45 / 0.678 does not terminate, so it comes out at the default precision.
		Assert.AreEqual(BigInteger.Parse("18207964601769911504424778761061946902654867256637"), result.Significand);
		Assert.AreEqual(-47, result.Exponent);
		Assert.AreEqual(PreciseNumber.MinimumDivisionPrecision, result.SignificantDigits);
	}

	[TestMethod]
	public void TestOperatorGreaterThan()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		Assert.IsTrue(number1 > number2, "12345 should be greater than 678");
	}

	[TestMethod]
	public void TestOperatorLessThan()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 123);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		Assert.IsTrue(number1 < number2, "123 should be less than 678");
	}

	[TestMethod]
	public void TestOperatorGreaterThanOrEqual()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 12345);
		Assert.IsTrue(number1 >= number2, "12345 should be greater than or equal to 12345");
	}

	[TestMethod]
	public void TestOperatorLessThanOrEqual()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 123);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		Assert.IsTrue(number1 <= number2, "123 should be less than or equal to 678");
	}

	[TestMethod]
	public void TestOperatorEqual()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 12345);
		Assert.AreEqual(number2, number1);
	}

	[TestMethod]
	public void TestOperatorNotEqual()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		Assert.AreNotEqual(number2, number1);
	}

	[TestMethod]
	public void TestGetHashCode()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(2, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(2, 12345);
		PreciseNumber number3 = PreciseNumber.CreateFromComponents(3, 12345);

		// Test if the same values produce the same hash code
		Assert.AreEqual(number1.GetHashCode(), number2.GetHashCode());

		// Test if different values produce different hash codes
		Assert.AreNotEqual(number1.GetHashCode(), number3.GetHashCode());

		// Additional edge cases
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber negativeOne = PreciseNumber.NegativeOne;

		Assert.AreEqual(zero.GetHashCode(), PreciseNumber.Zero.GetHashCode());
		Assert.AreEqual(one.GetHashCode(), PreciseNumber.One.GetHashCode());
		Assert.AreEqual(negativeOne.GetHashCode(), PreciseNumber.NegativeOne.GetHashCode());
	}

	[TestMethod]
	public void TestGetHashCodeAgreesWithEqualsForUnsanitizedValues()
	{
		// Equals compares numerically, so an un-sanitized 2.50 equals a sanitized 2.5. The hash
		// has to agree, or the two land in different buckets of a dictionary and lookups miss.
		(int Exponent, int Significand)[] unsanitized =
		[
			(-2, 250),      // 2.50
			(-3, 2500),     // 2.500
			(0, 100),       // 100
			(1, 10),        // 100
			(-1, -250),     // -25.0
			(0, 0),         // zero
			(5, 0),         // zero, at a non-zero exponent
		];

		foreach ((int exponent, int significand) in unsanitized)
		{
			PreciseNumber raw = PreciseNumber.CreateFromComponents(exponent, significand, sanitize: false);
			PreciseNumber sanitized = PreciseNumber.CreateFromComponents(exponent, significand);

			Assert.IsTrue(raw.Equals(sanitized), $"({exponent}, {significand}) should equal its sanitized form");
			Assert.AreEqual(
				sanitized.GetHashCode(),
				raw.GetHashCode(),
				$"({exponent}, {significand}) is Equals-equal to its sanitized form, so it must hash alike");
		}
	}

	[TestMethod]
	public void TestGetHashCodeAgreesWithEqualsAfterCommonizing()
	{
		// MakeCommonized hands back un-normalized values directly, which is the other way a
		// caller can reach an instance whose stored fields carry trailing zeros.
		PreciseNumber twoAndAHalf = PreciseNumber.CreateFromComponents(-1, 25);
		PreciseNumber thousandths = PreciseNumber.CreateFromComponents(-3, 1);

		(PreciseNumber commonized, PreciseNumber _) = PreciseNumber.MakeCommonized(twoAndAHalf, thousandths);

		Assert.IsTrue(commonized.Equals(twoAndAHalf));
		Assert.AreEqual(twoAndAHalf.GetHashCode(), commonized.GetHashCode());
	}

	[TestMethod]
	public void TestUnsanitizedValuesShareADictionarySlotWithTheirSanitizedForm()
	{
		// The contract violation as a caller meets it: a lookup that silently misses.
		Dictionary<PreciseNumber, string> lookup = new()
		{
			[PreciseNumber.CreateFromComponents(-1, 25)] = "two and a half",
		};

		PreciseNumber raw = PreciseNumber.CreateFromComponents(-2, 250, sanitize: false);

		Assert.IsTrue(lookup.TryGetValue(raw, out string? found), "2.50 should find the entry stored under 2.5");
		Assert.AreEqual("two and a half", found);
	}

	[TestMethod]
	public void TestEqualsObjectSameInstance()
	{
		PreciseNumber number = PreciseNumber.One;
		Assert.IsTrue(number.Equals((object)number), "Number should equal itself as object");
	}

	[TestMethod]
	public void TestEqualsObjectEquivalentInstance()
	{
		PreciseNumber number1 = PreciseNumber.One;
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 1);
		Assert.IsTrue(number1.Equals((object)number2), "Equivalent PreciseNumbers should be equal as objects");
	}

	[TestMethod]
	public void TestEqualsObjectDifferentInstance()
	{
		PreciseNumber number1 = PreciseNumber.One;
		PreciseNumber number2 = PreciseNumber.Zero;
		Assert.IsFalse(number1.Equals((object)number2), "Different PreciseNumbers should not be equal as objects");
	}

	[TestMethod]
	public void TestEqualsObjectNull()
	{
		PreciseNumber number = PreciseNumber.One;
		Assert.IsFalse(number.Equals(null), "PreciseNumber should not equal null");
	}

	[TestMethod]
	public void TestEqualsObjectDifferentType()
	{
		PreciseNumber number = PreciseNumber.One;
		string differentType = "1";
		Assert.IsFalse(number.Equals(differentType), "PreciseNumber should not equal a different type");
	}

	[TestMethod]
	public void TestToStringWithFormatAndInvariantCulture()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		string result = number.ToString("G", CultureInfo.InvariantCulture);
		Assert.AreEqual("123.45", result);
	}

	[TestMethod]
	public void TestToStringWithFormatAndSpecificCultureThrows()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.ThrowsExactly<CultureNotFoundException>(() => number.ToString("G", CultureInfo.GetCultureInfo("fr-FR")));
	}

	[TestMethod]
	public void TestToStringWithNullFormatAndInvariantCulture()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(3, 12345);
		string result = number.ToString(null, CultureInfo.InvariantCulture);
		Assert.AreEqual("12345000", result);
	}

	[TestMethod]
	public void TestToStringWithNullFormatAndSpecificCultureThrows()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(3, 12345);
		Assert.ThrowsExactly<CultureNotFoundException>(() => number.ToString(null, CultureInfo.GetCultureInfo("fr-FR")));
	}

	[TestMethod]
	public void TestToStringWithEmptyFormatAndInvariantCulture()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		string result = number.ToString("", CultureInfo.InvariantCulture);
		Assert.AreEqual("123.45", result);
	}

	[TestMethod]
	public void TestToStringWithEmptyFormatAndSpecificCultureThrows()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.ThrowsExactly<CultureNotFoundException>(() => number.ToString("", CultureInfo.GetCultureInfo("fr-FR")));
	}

	[TestMethod]
	public void TestTryFormatSufficientBuffer()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed with sufficient buffer");
		Assert.AreEqual("123.45", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatInsufficientBuffer()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[4];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsFalse(result, "TryFormat should fail with insufficient buffer");
		Assert.AreEqual(0, charsWritten);
	}

	[TestMethod]
	public void TestTryFormatEmptyFormat()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[50];
		string format = string.Empty;
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed with empty format");
		Assert.AreEqual("123.45", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatInvalidFormat()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		FormatException exception = Assert.ThrowsExactly<FormatException>(() => number.TryFormat(stackalloc char[50], out int charsWritten, "0.00", CultureInfo.InvariantCulture));
		Assert.Contains("'0.00'", exception.Message);
		Assert.Contains("F, N and E", exception.Message);
	}

	[TestMethod]
	public void TestTryFormatNullFormatProvider()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), null);

		Assert.IsTrue(result, "TryFormat should succeed with null format provider");
		Assert.AreEqual("123.45", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatSpecificCultureThrows()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.ThrowsExactly<CultureNotFoundException>(() => number.TryFormat(stackalloc char[50], out int charsWritten, "G", CultureInfo.GetCultureInfo("fr-FR")));
	}

	[TestMethod]
	public void TestTryFormatZero()
	{
		PreciseNumber number = PreciseNumber.Zero;
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed for zero");
		Assert.AreEqual("0", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatOne()
	{
		PreciseNumber number = PreciseNumber.One;
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed for one");
		Assert.AreEqual("1", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatNegativeOne()
	{
		PreciseNumber number = PreciseNumber.NegativeOne;
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed for negative one");
		Assert.AreEqual("-1", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatInteger()
	{
		PreciseNumber number = 3.ToPreciseNumber();
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed for integer");
		Assert.AreEqual("3", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatFloat()
	{
		PreciseNumber number = 3.0.ToPreciseNumber();
		Span<char> buffer = stackalloc char[50];
		string format = "G";
		bool result = number.TryFormat(buffer, out int charsWritten, format.AsSpan(), CultureInfo.InvariantCulture);

		Assert.IsTrue(result, "TryFormat should succeed for float");
		Assert.AreEqual("3", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestAddLargeNumbers()
	{
		PreciseNumber largeNumber1 = PreciseNumber.CreateFromComponents(100, BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNumber2 = PreciseNumber.CreateFromComponents(100, BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber result = largeNumber1 + largeNumber2;
		Assert.AreEqual(BigInteger.Parse("15845632502852867518708790067"), result.Significand);
		Assert.AreEqual(101, result.Exponent);
	}

	[TestMethod]
	public void TestSubtractLargeNumbers()
	{
		PreciseNumber largeNumber1 = PreciseNumber.CreateFromComponents(100, BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNumber2 = PreciseNumber.CreateFromComponents(100, BigInteger.Parse("39228162514264337593543950335"));
		PreciseNumber result = largeNumber1 - largeNumber2;
		Assert.AreEqual(BigInteger.Parse("4"), result.Significand);
		Assert.AreEqual(128, result.Exponent);
	}

	[TestMethod]
	public void TestMultiplyLargeNumbers()
	{
		PreciseNumber largeNumber1 = PreciseNumber.CreateFromComponents(50, BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNumber2 = PreciseNumber.CreateFromComponents(50, BigInteger.Parse("2"));
		PreciseNumber result = largeNumber1 * largeNumber2;
		Assert.AreEqual(BigInteger.Parse("15845632502852867518708790067"), result.Significand);
		Assert.AreEqual(101, result.Exponent);
	}

	[TestMethod]
	public void TestDivideLargeNumbers()
	{
		PreciseNumber largeNumber1 = PreciseNumber.CreateFromComponents(100, BigInteger.Parse("79228162514264337593543950335"));
		PreciseNumber largeNumber2 = PreciseNumber.CreateFromComponents(1, BigInteger.Parse("2"));
		PreciseNumber result = largeNumber1 / largeNumber2;
		Assert.AreEqual(BigInteger.Parse("396140812571321687967719751675"), result.Significand);
		Assert.AreEqual(98, result.Exponent);
	}

	[TestMethod]
	public void TestAddZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = zero + one;
		Assert.AreEqual(one, result);
	}

	[TestMethod]
	public void TestSubtractZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one - zero;
		Assert.AreEqual(one, result);
	}

	[TestMethod]
	public void TestMultiplyZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber result = one * zero;
		Assert.AreEqual(zero, result);
	}

	[TestMethod]
	public void TestDivideZero()
	{
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.ThrowsExactly<DivideByZeroException>(() => zero / zero);
	}

	[TestMethod]
	public void TestCreateFromFloatingPointSpecialValues()
	{
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.CreateFromFloatingPoint(double.NaN));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.CreateFromFloatingPoint(double.PositiveInfinity));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.CreateFromFloatingPoint(double.NegativeInfinity));
	}

	[TestMethod]
	public void TestCreateFromIntegerBoundaryValues()
	{
		PreciseNumber intMax = PreciseNumber.CreateFromInteger(int.MaxValue);
		Assert.AreEqual(BigInteger.Parse(int.MaxValue.ToString()), intMax.Significand);

		PreciseNumber intMin = PreciseNumber.CreateFromInteger(int.MinValue);
		Assert.AreEqual(BigInteger.Parse(int.MinValue.ToString()), intMin.Significand);

		PreciseNumber longMax = PreciseNumber.CreateFromInteger(long.MaxValue);
		Assert.AreEqual(BigInteger.Parse(long.MaxValue.ToString()), longMax.Significand);

		PreciseNumber longMin = PreciseNumber.CreateFromInteger(long.MinValue);
		Assert.AreEqual(BigInteger.Parse(long.MinValue.ToString()), longMin.Significand);
	}

	[TestMethod]
	public void TestNegativeExponentHandling()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-3, 12345);
		Assert.AreEqual(12345, number.Significand);
		Assert.AreEqual(-3, number.Exponent);

		PreciseNumber result = number.Round(2);
		Assert.AreEqual(1235, result.Significand); // After rounding, check if the exponent and significand are adjusted correctly
		Assert.AreEqual(-2, result.Exponent);
	}

	[TestMethod]
	public void TestHandlingTrailingZeros()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(2, 123000, true);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(5, number.Exponent); // Ensure trailing zeros are removed and exponent is adjusted correctly

		number = PreciseNumber.CreateFromComponents(-2, 123000, true);
		Assert.AreEqual(123, number.Significand);
		Assert.AreEqual(1, number.Exponent);
	}

	[TestMethod]
	public void TestToStringVariousFormats()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.AreEqual("1.23E+002", number.ToString("E2", CultureInfo.InvariantCulture));
		Assert.AreEqual("123.45", number.ToString("F2", CultureInfo.InvariantCulture));
		Assert.AreEqual("123.45", number.ToString("N2", CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestTryFormatVariousFormats()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[50];
		Assert.IsTrue(number.TryFormat(buffer, out int charsWritten, "E2".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual("1.23E+002", buffer[..charsWritten].ToString());
		Assert.IsTrue(number.TryFormat(buffer, out charsWritten, "F1".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual("123.5", buffer[..charsWritten].ToString());
		Assert.IsTrue(number.TryFormat(buffer, out charsWritten, "N2".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual("123.45", buffer[..charsWritten].ToString());
	}

	[TestMethod]
	public void TestTryFormatStandardFormatReturnsFalseWhenDestinationTooSmall()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Assert.IsFalse(number.TryFormat(stackalloc char[5], out int charsWritten, "F2".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual(0, charsWritten);
	}

	[TestMethod]
	[DataRow("1234.5678", "F2", "1234.57")]
	[DataRow("1234.5678", "F0", "1235")]
	[DataRow("1234.5", "F3", "1234.500")]
	[DataRow("0.005", "F2", "0.01")]
	[DataRow("-0.004", "F2", "0.00")]
	[DataRow("-1.005", "F2", "-1.01")]
	[DataRow("0.0001", "F6", "0.000100")]
	[DataRow("12000", "F1", "12000.0")]
	[DataRow("1234.5", "F", "1234.50")]
	[DataRow("0", "F2", "0.00")]
	[DataRow("1234567.891", "N2", "1,234,567.89")]
	[DataRow("-1234567.891", "N0", "-1,234,568")]
	[DataRow("999.995", "N2", "1,000.00")]
	[DataRow("123", "N2", "123.00")]
	[DataRow("1234.5678", "E5", "1.23457E+003")]
	[DataRow("1234.5678", "e2", "1.23e+003")]
	[DataRow("-0.00012345", "E3", "-1.235E-004")]
	[DataRow("9.9999", "E2", "1.00E+001")]
	[DataRow("5", "E0", "5E+000")]
	[DataRow("0", "E2", "0.00E+000")]
	[DataRow("12", "E", "1.200000E+001")]
	[DataRow("1234.5678", "R", "1234.5678")]
	[DataRow("1234.5678", "r", "1234.5678")]
	[DataRow("1234.5678", "G5", "1234.6")]
	[DataRow("1234.5678", "G0", "1234.5678")]
	public void TestToStringStandardFormats(string value, string format, string expected)
	{
		PreciseNumber number = PreciseNumber.Parse(value, CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, number.ToString(format, CultureInfo.InvariantCulture));
	}

	[TestMethod]
	[DataRow("12345", "G2", "1.2E+04")]
	[DataRow("12345", "g2", "1.2e+04")]
	[DataRow("123456789", "g5", "1.2346e+08")]
	[DataRow("-12345", "G2", "-1.2E+04")]
	[DataRow("99999", "G4", "1E+05")]
	[DataRow("12000", "G2", "1.2E+04")]
	[DataRow("1200", "G4", "1200")]
	[DataRow("12345", "G5", "12345")]
	[DataRow("123456", "G5", "1.2346E+05")]
	[DataRow("0.0001234", "G3", "0.000123")]
	[DataRow("0.00001234", "G3", "1.23E-05")]
	[DataRow("1e-30", "G3", "1E-30")]
	[DataRow("1.5e-1000000", "G3", "1.5E-1000000")]
	[DataRow("1e2000000000", "G5", "1E+2000000000")]
	[DataRow("0", "G3", "0")]
	public void TestGeneralFormatWithPrecisionSwitchesToScientificLikeDecimal(string value, string format, string expected)
	{
		PreciseNumber number = PreciseNumber.Parse(value, CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, number.ToString(format, CultureInfo.InvariantCulture));
	}

	[TestMethod]
	[DataRow("12345", "G2")]
	[DataRow("123456789", "g5")]
	[DataRow("-0.00001234", "G3")]
	[DataRow("0.0001234", "G3")]
	[DataRow("1234.5678", "G5")]
	[DataRow("1e-30", "G3")]
	public void TestGeneralFormatWithPrecisionMatchesDouble(string value, string format)
	{
		PreciseNumber number = PreciseNumber.Parse(value, CultureInfo.InvariantCulture);
		string expected = double.Parse(value, CultureInfo.InvariantCulture).ToString(format, CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, number.ToString(format, CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestInterpolatedGeneralFormatWithHugeExponentStaysShort()
	{
		PreciseNumber number = PreciseNumber.Parse("1e2000000000", CultureInfo.InvariantCulture);
		Assert.AreEqual("x = 1E+2000000000", string.Create(CultureInfo.InvariantCulture, $"x = {number:G3}"));
	}

	[TestMethod]
	public void TestInterpolatedFixedPointFormat()
	{
		PreciseNumber number = PreciseNumber.Parse("3.14159", CultureInfo.InvariantCulture);
		Assert.AreEqual("Value: 3.14", string.Create(CultureInfo.InvariantCulture, $"Value: {number:F2}"));
		Assert.AreEqual("3.14", string.Format(CultureInfo.InvariantCulture, "{0:N2}", number));
	}

	[TestMethod]
	public void TestStandardFormatsUseCultureSeparators()
	{
		PreciseNumber number = PreciseNumber.Parse("-1234567.891", CultureInfo.InvariantCulture);
		NumberFormatInfo german = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
		german.NumberDecimalSeparator = ",";
		german.NumberGroupSeparator = ".";
		Assert.AreEqual("-1.234.567,89", number.ToString("N2", german));
		Assert.AreEqual("-1234567,89", number.ToString("F2", german));
		Assert.AreEqual("-1,23E+006", number.ToString("E2", german));
	}

	[TestMethod]
	public void TestNumberFormatHonoursGroupSizesAndNegativePattern()
	{
		NumberFormatInfo numberFormat = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
		numberFormat.NumberGroupSizes = [3, 2];
		numberFormat.NumberNegativePattern = 0;
		PreciseNumber number = PreciseNumber.Parse("-123456789", CultureInfo.InvariantCulture);
		Assert.AreEqual("(12,34,56,789)", number.ToString("N0", numberFormat));
	}

	[TestMethod]
	public void TestScientificFormatReachesTinyExponentsWithoutFixedPointExpansion()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-1000000, 1);
		Assert.AreEqual("1.00E-1000000", number.ToString("E2", CultureInfo.InvariantCulture));
	}

	[TestMethod]
	[DataRow("0.00")]
	[DataRow("#,##0")]
	[DataRow("X")]
	[DataRow("C2")]
	[DataRow("R2")]
	[DataRow("F1000000000")]
	public void TestToStringUnsupportedFormatThrowsDescriptiveFormatException(string format)
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		FormatException exception = Assert.ThrowsExactly<FormatException>(() => number.ToString(format, CultureInfo.InvariantCulture));
		Assert.Contains(format, exception.Message);
	}

	[TestMethod]
	public void ToDouble()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(3, 12345); // 12345e3
		double result = preciseNumber.To<double>();
		Assert.AreEqual(12345e3, result);
	}

	[TestMethod]
	public void ToFloat()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(2, 12345); // 12345e2
		float result = preciseNumber.To<float>();
		Assert.AreEqual(12345e2f, result);
	}

	[TestMethod]
	public void ToDecimal()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(1, 12345); // 12345e1
		decimal result = preciseNumber.To<decimal>();
		Assert.AreEqual(12345e1m, result);
	}

	[TestMethod]
	public void ToInt()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(0, 12345); // 12345e0
		int result = preciseNumber.To<int>();
		Assert.AreEqual(12345, result);
	}

	[TestMethod]
	public void ToLong()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(0, 123456789012345); // 123456789012345e0
		long result = preciseNumber.To<long>();
		Assert.AreEqual(123456789012345L, result);
	}

	[TestMethod]
	public void ToBigInteger()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(5, 12345); // 12345e5
		BigInteger result = preciseNumber.To<BigInteger>();
		Assert.AreEqual(BigInteger.Parse("1234500000"), result);
	}

	[TestMethod]
	public void ToOverflow()
	{
		PreciseNumber preciseNumber = PreciseNumber.CreateFromComponents(1000, 12345); // This is a very large number
		Assert.ThrowsExactly<OverflowException>(() => preciseNumber.To<int>()); // This should throw an exception
	}

	[TestMethod]
	public void SquaredShouldReturnCorrectValue()
	{
		// Arrange
		PreciseNumber number = 3.ToPreciseNumber();
		PreciseNumber expected = 9.ToPreciseNumber();

		// Act
		PreciseNumber result = number.Squared();

		// Assert
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void CubedShouldReturnCorrectValue()
	{
		// Arrange
		PreciseNumber number = 3.ToPreciseNumber();
		PreciseNumber expected = 27.ToPreciseNumber();

		// Act
		PreciseNumber result = number.Cubed();

		// Assert
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void PowShouldReturnCorrectValue()
	{
		// Arrange
		PreciseNumber number = 2.ToPreciseNumber();
		PreciseNumber expected = 8.ToPreciseNumber();

		// Act
		PreciseNumber result = number.Pow(3.ToPreciseNumber());

		// Assert
		Assert.AreEqual(expected, result);

		Assert.AreEqual(PreciseNumber.One, PreciseNumber.One.Pow(10.ToPreciseNumber()));
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Zero.Pow(10.ToPreciseNumber()));

		// A fractional power is exp(y · ln x) on the significand, so it carries the type's own
		// precision rather than the seventeen digits the double fallback this replaced returned.
		result = number.Pow(2.5.ToPreciseNumber());
		expected = PreciseNumber.Parse("5.6568542494923801952067548968387923142786875015078", CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void PowZeroPowerShouldReturnOne()
	{
		// Arrange
		PreciseNumber number = 5.ToPreciseNumber();
		PreciseNumber expected = PreciseNumber.One;

		// Act
		PreciseNumber result = number.Pow(0.ToPreciseNumber());

		// Assert
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void PowNegativePowerShouldReturnCorrectValue()
	{
		// Arrange
		PreciseNumber number = 2.ToPreciseNumber();
		PreciseNumber expected = 0.125.ToPreciseNumber();

		// Act
		PreciseNumber result = number.Pow(-3.ToPreciseNumber());

		// Assert
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	[DataRow("2147483648", 1)]
	[DataRow("-2147483648", 1)]
	[DataRow("1e20", 1)]
	[DataRow("2147483649", -1)]
	[DataRow("-2147483649", -1)]
	[DataRow("2147483647", -1)]
	[DataRow("2", 1)]
	[DataRow("-3", -1)]
	public void PowOfNegativeOneIsParityOfAnyIntegerPower(string power, int expected)
	{
		PreciseNumber result = PreciseNumber.NegativeOne.Pow(PreciseNumber.Parse(power, CultureInfo.InvariantCulture));

		Assert.AreEqual(expected.ToPreciseNumber(), result, $"(-1)^{power}");
	}

	[TestMethod]
	public void TestExpWithZeroPower()
	{
		PreciseNumber result = PreciseNumber.Exp(0.ToPreciseNumber());
		PreciseNumber expected = PreciseNumber.One; // e^0 = 1
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestExpWithPositivePower()
	{
		PreciseNumber result = PreciseNumber.Exp(1.ToPreciseNumber());
		PreciseNumber expected = PreciseNumber.E; // e^1 = e
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestExpWithNegativePower()
	{
		PreciseNumber result = PreciseNumber.Exp(-1.ToPreciseNumber());

		// Exp is computed on the significand, so these are 1/e's own digits rather than the ones a
		// double needs to round-trip. The 17th is 2, where the double fallback this replaced rounded
		// it to 3.
		PreciseNumber expected = PreciseNumber.Parse("0.36787944117144232159552377016146086744581113103177", CultureInfo.InvariantCulture);

		Assert.AreEqual(expected, result);
		Assert.AreEqual(Math.Exp(-1), result.To<double>());
	}

	[TestMethod]
	public void TestExpWithLargePositivePower()
	{
		PreciseNumber result = PreciseNumber.Exp(5.ToPreciseNumber());
		PreciseNumber expected = PreciseNumber.Parse("148.41315910257660342111558004055227962348766759388", CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestExpWithLargeNegativePower()
	{
		PreciseNumber result = PreciseNumber.Exp(-5.ToPreciseNumber());
		PreciseNumber expected = PreciseNumber.Parse("0.0067379469990854670966360484231484242488495850273551", CultureInfo.InvariantCulture);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestRoundWithSamePrecision()
	{
		PreciseNumber number = 1234.5.ToPreciseNumber();
		PreciseNumber result = number.Round(1);
		Assert.AreEqual(number, result);
	}

	[TestMethod]
	public void TestDivideByZero()
	{
		PreciseNumber number = 1234.5.ToPreciseNumber();
		Assert.ThrowsExactly<DivideByZeroException>(() => number / PreciseNumber.Zero);
	}

	[TestMethod]
	public void TestModulusDoesNotScaleWhenTheAnswerNeedsNoAlignment()
	{
		PreciseNumber big = PreciseNumber.Parse("1e100000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber five = 5.ToPreciseNumber();

		long start = System.GC.GetAllocatedBytesForCurrentThread();
		PreciseNumber leftRemainder = five % big;
		long leftAllocated = System.GC.GetAllocatedBytesForCurrentThread() - start;

		Assert.AreEqual(five, leftRemainder);
		Assert.IsTrue(leftAllocated < 16 * 1024, $"5 % 1e100000 allocated {leftAllocated} bytes");

		PreciseNumber million = PreciseNumber.Parse("1e1000000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber seven = 7.ToPreciseNumber();
		start = System.GC.GetAllocatedBytesForCurrentThread();
		PreciseNumber rightRemainder = million % seven;
		long rightAllocated = System.GC.GetAllocatedBytesForCurrentThread() - start;

		Assert.AreEqual(4.ToPreciseNumber(), rightRemainder);
		Assert.IsTrue(rightAllocated < 16 * 1024, $"1e1000000 % 7 allocated {rightAllocated} bytes");

		PreciseNumber huge = PreciseNumber.Parse("1e2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber negativeFive = (-5).ToPreciseNumber();
		Assert.AreEqual(five, five % huge);
		Assert.AreEqual(negativeFive, negativeFive % huge);
		Assert.AreEqual(4.ToPreciseNumber(), million % seven);
		Assert.AreEqual((-4).ToPreciseNumber(), (-million) % seven);
	}

	[TestMethod]
	public void TestModZero()
	{
		PreciseNumber number = 1234.5.ToPreciseNumber();
		Assert.ThrowsExactly<DivideByZeroException>(() => number % PreciseNumber.Zero);
	}

	[TestMethod]
	public void TestDivideBySelf()
	{
		PreciseNumber number = 1234.5.ToPreciseNumber();
		PreciseNumber result = number / number;
		Assert.AreEqual(PreciseNumber.One, result);
	}

	[TestMethod]
	public void TestEasyMultiplies()
	{
		PreciseNumber two = 2.ToPreciseNumber();
		Assert.AreEqual(two, PreciseNumber.One * two);
		Assert.AreEqual(two, two * PreciseNumber.One);
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Zero * PreciseNumber.One);
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.One * PreciseNumber.Zero);
	}

	[TestMethod]
	public void TestParseWithValidInput()
	{
		ReadOnlySpan<char> input = "1.23E4".AsSpan();
		PreciseNumber expected = 1.23e4.ToPreciseNumber();
		PreciseNumber result = PreciseNumber.Parse(input, NumberStyles.Any, null);
		Assert.AreEqual(expected, result);

		result = PreciseNumber.Parse(input, null);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestParseWithZero()
	{
		ReadOnlySpan<char> input = "0".AsSpan();
		PreciseNumber result = PreciseNumber.Parse(input, NumberStyles.Any, null);
		Assert.AreEqual(PreciseNumber.Zero, result);
	}

	[TestMethod]
	public void TestParseWithNegativeInput()
	{
		ReadOnlySpan<char> input = "-5.67E-2".AsSpan();
		PreciseNumber expected = -5.67e-2.ToPreciseNumber();
		PreciseNumber result = PreciseNumber.Parse(input, NumberStyles.Any, null);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestParseWithInvalidInput()
	{
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse("1.2.3E4".AsSpan(), NumberStyles.Any, null));
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse("invalid".AsSpan(), NumberStyles.Any, null));
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse(string.Empty.AsSpan(), NumberStyles.Any, null));
	}

	[TestMethod]
	public void TestParseStringWithValidInput()
	{
		string input = "1.23E4";
		PreciseNumber expected = 1.23e4.ToPreciseNumber();
		PreciseNumber result = PreciseNumber.Parse(input, NumberStyles.Any, null);
		Assert.AreEqual(expected, result);

		result = PreciseNumber.Parse(input, null);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestParseStringWithNegativeInput()
	{
		string input = "-5.67E-2";
		PreciseNumber expected = -5.67e-2.ToPreciseNumber();
		PreciseNumber result = PreciseNumber.Parse(input, NumberStyles.Any, null);
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestParseStringWithInvalidInput()
	{
		string input = "invalid";
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse(input, NumberStyles.Any, null));
	}

	[TestMethod]
	public void TestTryParseWithValidInput()
	{
		ReadOnlySpan<char> input = "1.23E4".AsSpan();
		PreciseNumber expected = 1.23e4.ToPreciseNumber();
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsTrue(success, "TryParse should succeed with valid input");
		Assert.AreEqual(expected, result);

		success = PreciseNumber.TryParse(input, provider: null, out result);
		Assert.IsTrue(success, "TryParse should succeed with valid input and null provider");
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestTryParseWithNegativeInput()
	{
		ReadOnlySpan<char> input = "-5.67E-2".AsSpan();
		PreciseNumber expected = -5.67e-2.ToPreciseNumber();
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsTrue(success, "TryParse should succeed with negative input");
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestTryParseWithInvalidInput()
	{
		ReadOnlySpan<char> input = "invalid".AsSpan();
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsFalse(success, "TryParse should fail with invalid input");
		Assert.AreEqual(default, result);
	}

	[TestMethod]
	public void TestTryParseStringWithValidInput()
	{
		string input = "1.23E4";
		PreciseNumber expected = 1.23e4.ToPreciseNumber();
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsTrue(success, "TryParse should succeed with valid string input");
		Assert.AreEqual(expected, result);

		success = PreciseNumber.TryParse(input, null, out result);
		Assert.IsTrue(success, "TryParse should succeed with valid string input and null provider");
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestTryParseStringWithNegativeInput()
	{
		string input = "-5.67E-2";
		PreciseNumber expected = -5.67e-2.ToPreciseNumber();
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsTrue(success, "TryParse should succeed with negative string input");
		Assert.AreEqual(expected, result);
	}

	[TestMethod]
	public void TestTryParseStringWithInvalidInput()
	{
		string input = "invalid";
		bool success = PreciseNumber.TryParse(input, NumberStyles.Any, null, out PreciseNumber result);
		Assert.IsFalse(success, "TryParse should fail with invalid string input");
		Assert.AreEqual(default, result);
	}

	[TestMethod]
	public void TestParseRejectsExponentsOutsideIntRange()
	{
		foreach (string input in new[] { "1e99999999999", "1e-99999999999", "1.5E-2147483648", "10E2147483647" })
		{
			Assert.ThrowsExactly<OverflowException>(() => PreciseNumber.Parse(input, CultureInfo.InvariantCulture), input);
			bool success = PreciseNumber.TryParse(input, null, out PreciseNumber result);
			Assert.IsFalse(success, input);
			Assert.AreEqual(PreciseNumber.Zero, result, input);
		}

		Assert.AreEqual(int.MinValue, PreciseNumber.Parse("1E-2147483648", CultureInfo.InvariantCulture).Exponent);
		Assert.AreEqual(int.MaxValue, PreciseNumber.Parse("1E2147483647", CultureInfo.InvariantCulture).Exponent);
	}

	// E, Tau and Pi are pinned by PreciseNumberConstantTests, which checks each of them digit for
	// digit against an independent computation rather than against a second copy of the literal.

	[TestMethod]
	public void TestNotEqual()
	{
		PreciseNumber number1 = PreciseNumber.CreateFromComponents(0, 12345);
		PreciseNumber number2 = PreciseNumber.CreateFromComponents(0, 678);
		PreciseNumber number3 = PreciseNumber.CreateFromComponents(0, 12345);

		Assert.IsTrue(PreciseNumber.NotEqual(number1, number2), "12345 should not equal 678");
		Assert.IsFalse(PreciseNumber.NotEqual(number1, number3), "12345 should equal 12345");
	}
	[TestMethod]
	public void TestCompareToINumberWithNull()
	{
		PreciseNumber one = PreciseNumber.One;
		Assert.AreEqual(1, one.CompareTo<PreciseNumber>(null!));
	}

	[TestMethod]
	public void TestCompareToINumberWithSmallerValue()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber zero = PreciseNumber.Zero;
		Assert.IsGreaterThan(0, one.CompareTo<PreciseNumber>(zero), "One should compare greater than zero");
	}

	[TestMethod]
	public void TestCompareToINumberWithLargerValue()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber two = 2.ToPreciseNumber();
		Assert.IsLessThan(0, one.CompareTo<PreciseNumber>(two), "One should compare less than two");
	}

	[TestMethod]
	public void TestCompareToINumberWithEqualValue()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber anotherOne = 1.ToPreciseNumber();
		Assert.AreEqual(0, one.CompareTo<PreciseNumber>(anotherOne));
	}

	[TestMethod]
	public void TryCreate_WithIntegerInput_ReturnsTrueAndCreatesPreciseNumber()
	{
		// Arrange
		int input = 42;

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed with integer input");
		Assert.AreEqual(input, preciseNumber.To<int>());
	}

	[TestMethod]
	public void TryCreate_WithFloatingPointInput_ReturnsTrueAndCreatesPreciseNumber()
	{
		// Arrange
		double input = 42.42;

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed with floating point input");
		Assert.AreEqual(input, preciseNumber.To<double>());
	}

	[TestMethod]
	public void TryCreate_InputIsPreciseNumber_ReturnsTrue()
	{
		// Arrange
		PreciseNumber input = new(2, new BigInteger(12345));

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed when input is PreciseNumber");
		Assert.AreEqual(input, preciseNumber);
	}

	[TestMethod]
	public void TryCreate_WithPreciseNumber_ReturnsTrue()
	{
		// Arrange
		PreciseNumber input = PreciseNumber.One;

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed with PreciseNumber input");
		Assert.AreEqual(input, preciseNumber);
	}

	[TestMethod]
	public void TryCreate_WithBinaryInteger_ReturnsTrue()
	{
		// Arrange
		int input = 42;

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed with binary integer input");
		Assert.AreEqual(PreciseNumber.CreateFromInteger(input), preciseNumber);
	}

	[TestMethod]
	public void TryCreate_WithFloatingPoint_ReturnsTrue()
	{
		// Arrange
		double input = 3.14;

		// Act
		bool result = PreciseNumberExtensions.TryCreate(input, out PreciseNumber preciseNumber);

		// Assert
		Assert.IsTrue(result, "TryCreate should succeed with floating point input");
		Assert.AreEqual(PreciseNumber.CreateFromFloatingPoint(input), preciseNumber);
	}

	[TestMethod]
	public void TestCountDigitsMatchesDecimalText()
	{
		Assert.AreEqual(0, PreciseNumber.CountDigits(BigInteger.Zero));

		for (int digits = 1; digits <= 220; digits++)
		{
			BigInteger power = BigInteger.Pow(10, digits);

			Assert.AreEqual(digits, PreciseNumber.CountDigits(power - 1), $"10^{digits} - 1 should have {digits} digits");
			Assert.AreEqual(digits + 1, PreciseNumber.CountDigits(power), $"10^{digits} should have {digits + 1} digits");
			Assert.AreEqual(digits + 1, PreciseNumber.CountDigits(power + 1), $"10^{digits} + 1 should have {digits + 1} digits");
			Assert.AreEqual(digits + 1, PreciseNumber.CountDigits(-power), $"-10^{digits} should have {digits + 1} digits");
		}
	}

	[TestMethod]
	public void TestDivideIsExactWhenTheQuotientTerminates()
	{
		// A quotient terminates exactly when the reduced denominator is a product of twos and
		// fives, and those come out exact however many digits that takes.
		(int Numerator, int Denominator, string Expected)[] cases =
		[
			(1, 2, "0.5"),
			(1, 4, "0.25"),
			(1, 5, "0.2"),
			(1, 8, "0.125"),
			(1, 10, "0.1"),
			(1, 16, "0.0625"),
			(1, 20, "0.05"),
			(1, 25, "0.04"),
			(3, 8, "0.375"),
			(-3, 8, "-0.375"),
			(7, 1, "7"),
		];

		foreach ((int numerator, int denominator, string expected) in cases)
		{
			PreciseNumber quotient = numerator.ToPreciseNumber() / denominator.ToPreciseNumber();
			Assert.AreEqual(expected, quotient.ToString(CultureInfo.InvariantCulture), $"{numerator}/{denominator}");
		}
	}

	[TestMethod]
	public void TestDivideIsExactWhenTheDenominatorOnlyTerminatesAfterReduction()
	{
		// The denominators here carry factors that are neither two nor five, so they only
		// terminate once the numerator has cancelled them: 91/7 is 13, 6/3 is 2, 22/11 is 2.
		// Asking for fewer significant digits than the exact answer needs is what exposes it -
		// at the default precision the rounded path happens to land on the same value.
		(int Numerator, int Denominator, string Expected)[] cases =
		[
			(91, 7, "13"),
			(6, 3, "2"),
			(22, 11, "2"),
			(-91, 7, "-13"),
			(91, -7, "-13"),
			(126, 14, "9"),
			(1001, 7, "143"),
		];

		foreach ((int numerator, int denominator, string expected) in cases)
		{
			PreciseNumber quotient = PreciseNumber.Divide(
				numerator.ToPreciseNumber(),
				denominator.ToPreciseNumber(),
				1);

			Assert.AreEqual(expected, quotient.ToString(CultureInfo.InvariantCulture), $"{numerator}/{denominator} at 1 significant digit");
		}
	}

	[TestMethod]
	public void TestDivideStillRoundsWhenReductionLeavesANonTerminatingDenominator()
	{
		// Reducing must not be mistaken for terminating: 14/6 reduces to 7/3, whose denominator
		// still has a factor of three, so the quotient repeats and the requested precision applies.
		PreciseNumber fourteen = 14.ToPreciseNumber();
		PreciseNumber six = 6.ToPreciseNumber();

		Assert.AreEqual("2", PreciseNumber.Divide(fourteen, six, 1).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("2.33", PreciseNumber.Divide(fourteen, six, 3).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("2.3333", PreciseNumber.Divide(fourteen, six, 5).ToString(CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestDivideKeepsEveryDigitOfALongTerminatingQuotient()
	{
		// 2^-64 terminates, but only after 64 decimal places - far more than the default
		// precision would allow, and far more than a double could carry.
		PreciseNumber quotient = PreciseNumber.One / PreciseNumber.CreateFromComponents(0, BigInteger.Pow(2, 64));

		Assert.AreEqual(
			"0.0000000000000000000542101086242752217003726400434970855712890625",
			quotient.ToString(CultureInfo.InvariantCulture));

		// Exact means exact: multiplying back reproduces the dividend.
		Assert.AreEqual(PreciseNumber.One, quotient * PreciseNumber.CreateFromComponents(0, BigInteger.Pow(2, 64)));
	}

	[TestMethod]
	public void TestDivideProducesTheRequestedPrecisionWhenTheQuotientRepeats()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber three = 3.ToPreciseNumber();

		Assert.AreEqual("0.3", PreciseNumber.Divide(one, three, 1).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("0.333", PreciseNumber.Divide(one, three, 3).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual(20, PreciseNumber.Divide(one, three, 20).SignificantDigits);
		Assert.AreEqual(200, PreciseNumber.Divide(one, three, 200).SignificantDigits);
	}

	[TestMethod]
	public void TestDivideRoundsHalfAwayFromZero()
	{
		PreciseNumber two = 2.ToPreciseNumber();
		PreciseNumber three = 3.ToPreciseNumber();
		PreciseNumber five = 5.ToPreciseNumber();
		PreciseNumber nine = 9.ToPreciseNumber();

		// 0.666... rounds up, 0.333... rounds down, and the sign does not change which way.
		Assert.AreEqual("0.667", PreciseNumber.Divide(two, three, 3).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("0.333", PreciseNumber.Divide(PreciseNumber.One, three, 3).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("-0.667", PreciseNumber.Divide(-two, three, 3).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("-0.333", PreciseNumber.Divide(-PreciseNumber.One, three, 3).ToString(CultureInfo.InvariantCulture));

		// 0.555... cut after one digit sits just above the halfway mark, so it rounds away.
		Assert.AreEqual("0.6", PreciseNumber.Divide(five, nine, 1).ToString(CultureInfo.InvariantCulture));
		Assert.AreEqual("-0.6", PreciseNumber.Divide(-five, nine, 1).ToString(CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestDivideNeverReducesTheOperandsPrecision()
	{
		// An operand carrying more digits than the floor pulls the quotient up to match it.
		PreciseNumber wide = PreciseNumber.Parse(new string('7', 120), CultureInfo.InvariantCulture);
		PreciseNumber three = 3.ToPreciseNumber();

		Assert.AreEqual(120, (wide / three).SignificantDigits);
		Assert.AreEqual(120, (three / wide).SignificantDigits);
		Assert.AreEqual(PreciseNumber.MinimumDivisionPrecision, (three / 7.ToPreciseNumber()).SignificantDigits);
	}

	[TestMethod]
	public void TestDivideRejectsNonPositivePrecision()
	{
		PreciseNumber one = PreciseNumber.One;
		PreciseNumber three = 3.ToPreciseNumber();

		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Divide(one, three, 0));
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Divide(one, three, -1));
	}

	[TestMethod]
	public void TestDivideZeroDividend()
	{
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Zero / 3.ToPreciseNumber());
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.Zero / PreciseNumber.NegativeOne);
	}

	[TestMethod]
	public void TestDivideRoundTripsThroughMultiplication()
	{
		// For a terminating quotient the round trip is exact, which is the strongest statement
		// that can be made about a division.
		foreach (int denominator in new[] { 2, 4, 5, 8, 10, 16, 20, 25, 32, 50, 64, 100, 125, 128 })
		{
			PreciseNumber divisor = denominator.ToPreciseNumber();
			PreciseNumber quotient = 123456789.ToPreciseNumber() / divisor;

			Assert.AreEqual(123456789.ToPreciseNumber(), quotient * divisor, $"123456789/{denominator}");
		}
	}

	[TestMethod]
	public void TestPow10IsCorrectAcrossCacheBoundaries()
	{
		// The cache starts at 128 entries, grows on demand up to 1024, and computes anything
		// beyond that per call. Every one of those transitions must produce the same value.
		foreach (int exponent in new[] { 0, 1, 127, 128, 129, 255, 256, 257, 1023, 1024, 1025, 2048 })
		{
			Assert.AreEqual(BigInteger.Pow(10, exponent), PreciseNumber.Pow10(exponent), $"10^{exponent}");
		}

		// Ascending and descending, to exercise both a grown cache and one grown past the request.
		for (int exponent = 0; exponent <= 300; exponent++)
		{
			Assert.AreEqual(BigInteger.Pow(10, exponent), PreciseNumber.Pow10(exponent), $"10^{exponent}");
		}

		for (int exponent = 300; exponent >= 0; exponent--)
		{
			Assert.AreEqual(BigInteger.Pow(10, exponent), PreciseNumber.Pow10(exponent), $"10^{exponent}");
		}
	}

	[TestMethod]
	public void TestPow10RejectsNegativeExponents() =>
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.Pow10(-1));

	[TestMethod]
	public void TestSanitizeStripsLongRunsOfTrailingZeros()
	{
		BigInteger significand = BigInteger.Parse("1234567", CultureInfo.InvariantCulture) * BigInteger.Pow(10, 200);
		PreciseNumber number = PreciseNumber.CreateFromComponents(-5, significand);

		Assert.AreEqual(new BigInteger(1234567), number.Significand);
		Assert.AreEqual(195, number.Exponent);
		Assert.AreEqual(7, number.SignificantDigits);
	}

	[TestMethod]
	public void TestMultiplyWithWidelySeparatedExponents()
	{
		PreciseNumber left = PreciseNumber.CreateFromComponents(500, 3);
		PreciseNumber right = PreciseNumber.CreateFromComponents(-500, 7);

		PreciseNumber result = left * right;

		Assert.AreEqual(new BigInteger(21), result.Significand);
		Assert.AreEqual(0, result.Exponent);
	}

	[TestMethod]
	public void TestDivideWithExponentsBeyondDoubleRange()
	{
		PreciseNumber left = PreciseNumber.CreateFromComponents(-400, 7);
		PreciseNumber right = PreciseNumber.CreateFromComponents(-400, 3);

		PreciseNumber result = left / right;

		Assert.AreEqual("2.3333333333333333333333333333333333333333333333333", result.ToString(CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestComparisonAcrossWidelySeparatedExponents()
	{
		PreciseNumber tiny = PreciseNumber.CreateFromComponents(-400, 1);
		PreciseNumber huge = PreciseNumber.CreateFromComponents(400, 1);

		Assert.IsTrue(tiny < huge);
		Assert.IsTrue(huge > tiny);
		Assert.IsTrue(-huge < -tiny);
		Assert.IsTrue(-tiny > -huge);
		Assert.IsFalse(tiny == huge);
		Assert.IsGreaterThan(0, huge.CompareTo(tiny));
		Assert.IsLessThan(0, tiny.CompareTo(huge));
	}

	[TestMethod]
	public void TestPowWithLargeIntegerExponent()
	{
		PreciseNumber two = 2.ToPreciseNumber();

		PreciseNumber result = two.Pow(64.ToPreciseNumber());

		Assert.AreEqual(BigInteger.Pow(2, 64), result.Significand * BigInteger.Pow(10, result.Exponent));
	}

	[TestMethod]
	public void TestTryFormatWithExactlySizedBuffer()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-5, 12345);
		string expected = number.ToString(CultureInfo.InvariantCulture);
		Assert.AreEqual("0.12345", expected);

		Span<char> exact = stackalloc char[expected.Length];
		Assert.IsTrue(number.TryFormat(exact, out int charsWritten, "G".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual(expected, exact[..charsWritten].ToString());

		Span<char> tooSmall = stackalloc char[expected.Length - 1];
		Assert.IsFalse(number.TryFormat(tooSmall, out charsWritten, "G".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual(0, charsWritten);
	}

	[TestMethod]
	public void TestTryFormatDoesNotDisturbTheRestOfTheBuffer()
	{
		PreciseNumber number = PreciseNumber.CreateFromComponents(-2, 12345);
		Span<char> buffer = stackalloc char[20];
		buffer.Fill('x');

		Assert.IsTrue(number.TryFormat(buffer, out int charsWritten, "G".AsSpan(), CultureInfo.InvariantCulture));
		Assert.AreEqual("123.45", buffer[..charsWritten].ToString());
		Assert.AreEqual("xxxxxxxxxxxxxx", buffer[charsWritten..].ToString());
	}

	[TestMethod]
	public void TestParseWithoutAnyDigitsThrows()
	{
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse("-".AsSpan(), NumberStyles.Any, null));
		Assert.ThrowsExactly<FormatException>(() => PreciseNumber.Parse(".".AsSpan(), NumberStyles.Any, null));
	}

	[TestMethod]
	public void TestParseRoundTripsLongDecimals()
	{
		// No trailing zero, so the sanitized round trip is exact.
		const string text = "123456789012345678901234567890.123456789012345678901234567891";

		PreciseNumber parsed = PreciseNumber.Parse(text, CultureInfo.InvariantCulture);

		Assert.AreEqual(text, parsed.ToString(CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestCountDecimalDigitsAtExtremeExponents()
	{
		PreciseNumber tiny = PreciseNumber.CreateFromComponents(int.MinValue, BigInteger.One);
		Assert.AreEqual(-(long)int.MinValue, tiny.CountDecimalDigits());

		PreciseNumber huge = PreciseNumber.CreateFromComponents(int.MaxValue, BigInteger.One);
		Assert.AreEqual(0L, huge.CountDecimalDigits());
	}

	[TestMethod]
	public void TestTryFormatAtExtremeExponentsThrowsOverflow()
	{
		// The text these need is longer than any string can hold. That is a property of the
		// value, not of the destination, so false would only invite the caller to grow its
		// buffer and retry forever.
		foreach (int exponent in new[] { int.MinValue, int.MaxValue })
		{
			PreciseNumber number = PreciseNumber.CreateFromComponents(exponent, BigInteger.One);

			Assert.ThrowsExactly<OverflowException>(
				() => number.TryFormat(new char[64], out _, "G".AsSpan(), CultureInfo.InvariantCulture),
				$"TryFormat should overflow for an exponent of {exponent}");
		}
	}

	[TestMethod]
	public void TestTryFormatReturnsFalseWhenOnlyTheDestinationIsTooSmall()
	{
		Span<char> buffer = stackalloc char[64];
		foreach (int exponent in new[] { -1000, 1000 })
		{
			PreciseNumber number = PreciseNumber.CreateFromComponents(exponent, BigInteger.One);

			bool result = number.TryFormat(buffer, out int charsWritten, "G".AsSpan(), CultureInfo.InvariantCulture);

			Assert.IsFalse(result, $"TryFormat should fail for an exponent of {exponent}");
			Assert.AreEqual(0, charsWritten);
		}
	}

	[TestMethod]
	public async Task TestInterpolationAndAppendAtExtremeExponentsFailPromptly()
	{
		// Most of these callers grow their buffer and retry whenever TryFormat returns false, so
		// they only stop if it throws. Append(object) goes through ToString instead, and is here
		// to show both paths agree. Each runs on its own task so a regression fails the test
		// rather than hanging it.
		foreach (string text in new[] { "1e-2147483648", "1e2147483647" })
		{
			PreciseNumber number = PreciseNumber.Parse(text, CultureInfo.InvariantCulture);
			Func<string>[] formatters =
			[
				() => $"{number}",
				() => new System.Text.StringBuilder().Append(number).ToString(),
				() => new System.Text.StringBuilder().Append($"{number}").ToString(),
				() => new System.Text.StringBuilder().AppendFormat(CultureInfo.InvariantCulture, "{0}", number).ToString(),
				() => string.Format(CultureInfo.InvariantCulture, "{0}", number),
			];

			foreach (Func<string> format in formatters)
			{
				Task<string> attempt = Task.Run(format);
				Task finished = await Task.WhenAny(attempt, Task.Delay(TimeSpan.FromSeconds(10))).ConfigureAwait(false);

				Assert.AreSame(attempt, finished, $"Formatting {text} should not hang");
				await Assert.ThrowsExactlyAsync<OverflowException>(() => attempt).ConfigureAwait(false);
			}
		}
	}

	[TestMethod]
	public void TestToStringAtExtremeExponentsThrowsOverflow()
	{
		// Neither value can exist as a string in fixed point notation, so the failure should say
		// so rather than surface as an allocation or negation error.
		foreach (int exponent in new[] { int.MinValue, int.MaxValue })
		{
			PreciseNumber number = PreciseNumber.CreateFromComponents(exponent, BigInteger.One);

			Assert.ThrowsExactly<OverflowException>(
				() => number.ToString(CultureInfo.InvariantCulture),
				$"ToString should overflow for an exponent of {exponent}");
		}
	}

	[TestMethod]
	public void TestParseThenFormatAtExtremeExponentsRoundTrips()
	{
		// Parse accepts any exponent that fits an int, so formatting has to answer for one.
		PreciseNumber tiny = PreciseNumber.Parse("1E-2147483648", NumberStyles.Float, CultureInfo.InvariantCulture);
		Assert.AreEqual(int.MinValue, tiny.Exponent);
		Assert.ThrowsExactly<OverflowException>(() => tiny.ToString(CultureInfo.InvariantCulture));

		PreciseNumber huge = PreciseNumber.Parse("1E2147483647", NumberStyles.Float, CultureInfo.InvariantCulture);
		Assert.AreEqual(int.MaxValue, huge.Exponent);
		Assert.ThrowsExactly<OverflowException>(() => huge.ToString(CultureInfo.InvariantCulture));
	}

	[TestMethod]
	public void TestMultiplyThrowsOverflowWhenTheExponentLeavesTheIntRange()
	{
		PreciseNumber big = PreciseNumber.Parse("1e2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber small = PreciseNumber.Parse("1e-2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);

		// Wrapping would give 1e-294967296 and 1e+294967296, off by billions of orders of magnitude.
		Assert.ThrowsExactly<OverflowException>(() => big * big);
		Assert.ThrowsExactly<OverflowException>(() => small * small);
		Assert.ThrowsExactly<OverflowException>(() => PreciseNumber.Pow(big, 2.ToPreciseNumber()));

		// Exponents that still fit are unaffected.
		Assert.AreEqual(PreciseNumber.One, big * small);
	}

	[TestMethod]
	public void TestAddSubtractModThrowOverflowWhenTheExponentsAreTooFarApartToAlign()
	{
		PreciseNumber big = PreciseNumber.Parse("1e2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber small = PreciseNumber.Parse("1e-2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);

		// The exponents are 4e9 apart; the difference wrapped to -294967296 and reached Pow10 as an
		// ArgumentOutOfRangeException, unlike the OverflowException Multiply and Divide throw.
		Assert.ThrowsExactly<OverflowException>(() => big + small);
		Assert.ThrowsExactly<OverflowException>(() => small + big);
		Assert.ThrowsExactly<OverflowException>(() => big - small);
		Assert.ThrowsExactly<OverflowException>(() => small - big);
		Assert.ThrowsExactly<OverflowException>(() => big % small);
		// A dividend smaller than the divisor is its own remainder, so it needs no alignment.
		Assert.AreEqual(small, small % big);

		// Exponents that are close enough to align are unaffected.
		Assert.AreEqual(PreciseNumber.Parse("2e2000000000", NumberStyles.Float, CultureInfo.InvariantCulture), big + big);
		Assert.AreEqual(PreciseNumber.Zero, small - small);
	}

	[TestMethod]
	public void TestDivideThrowsOverflowWhenTheExponentLeavesTheIntRange()
	{
		PreciseNumber big = PreciseNumber.Parse("1e2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);
		PreciseNumber small = PreciseNumber.Parse("1e-2000000000", NumberStyles.Float, CultureInfo.InvariantCulture);

		Assert.ThrowsExactly<OverflowException>(() => big / small);
		Assert.ThrowsExactly<OverflowException>(() => small / big);

		// Exponents that still fit are unaffected.
		Assert.AreEqual(PreciseNumber.One, big / big);
	}

	[TestMethod]
	public void TestDivideThrowsOverflowWhenScalingTheQuotientLeavesTheIntRange()
	{
		PreciseNumber tiny = PreciseNumber.Parse("1E-2147483648", NumberStyles.Float, CultureInfo.InvariantCulture);

		// An exact quotient: 1e-2147483648 / 2 is 5e-2147483649, one place past int.MinValue.
		Assert.ThrowsExactly<OverflowException>(() => tiny / PreciseNumber.CreateFromComponents(0, 2));

		// A rounded quotient: a third needs its digits below int.MinValue too.
		Assert.ThrowsExactly<OverflowException>(() => tiny / PreciseNumber.CreateFromComponents(0, 3));
		Assert.ThrowsExactly<OverflowException>(() => PreciseNumber.Divide(tiny, PreciseNumber.CreateFromComponents(0, 3), 5));
	}

	[TestMethod]
	public void TestRoundAtExtremeNegativeExponentGivesZero()
	{
		// Every significant digit sits far below the requested place, so the value rounds away.
		PreciseNumber tiny = PreciseNumber.CreateFromComponents(int.MinValue, BigInteger.One);

		Assert.AreEqual(PreciseNumber.Zero, tiny.Round(2));
	}

	[TestMethod]
	public void TestFormatAtLargeButRepresentableExponents()
	{
		// Still fixed point, and still the full run of zeros, but a length a string can hold.
		PreciseNumber tiny = PreciseNumber.CreateFromComponents(-1000, BigInteger.One);
		string tinyText = tiny.ToString(CultureInfo.InvariantCulture);
		Assert.AreEqual(1002, tinyText.Length);
		Assert.AreEqual("0.", tinyText[..2]);
		Assert.AreEqual('1', tinyText[^1]);

		PreciseNumber huge = PreciseNumber.CreateFromComponents(1000, BigInteger.One);
		string hugeText = huge.ToString(CultureInfo.InvariantCulture);
		Assert.AreEqual(1001, hugeText.Length);
		Assert.AreEqual('1', hugeText[0]);
		Assert.AreEqual(new string('0', 1000), hugeText[1..]);
	}
}
