// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

using System.Globalization;

[TestClass]
public class PreciseNumberValueTypeTests
{
	private const int Iterations = 1000;

	[TestMethod]
	public void PreciseNumberIsAValueType()
	{
		Assert.IsTrue(typeof(PreciseNumber).IsValueType, "PreciseNumber should be a value type");
	}

	[TestMethod]
	public void DefaultEqualsZero()
	{
		PreciseNumber value = default;

		Assert.AreEqual(PreciseNumber.Zero, value);
		Assert.AreEqual(PreciseNumber.Zero.GetHashCode(), value.GetHashCode());
		Assert.AreEqual(PreciseNumber.Zero.Exponent, value.Exponent);
		Assert.AreEqual(PreciseNumber.Zero.Significand, value.Significand);
		Assert.AreEqual(PreciseNumber.Zero.SignificantDigits, value.SignificantDigits);
	}

	[TestMethod]
	public void DefaultBehavesAsZero()
	{
		PreciseNumber value = default;

		Assert.IsTrue(PreciseNumber.IsZero(value), "default should be zero");
		Assert.AreEqual("0", value.ToString());
		Assert.AreEqual(PreciseNumber.One, value + PreciseNumber.One);
		Assert.AreEqual(PreciseNumber.Zero, value * PreciseNumber.One);
		Assert.AreEqual(0, value.CompareTo(PreciseNumber.Zero));
	}

	[TestMethod]
	public void CompareToNullObjectIsGreater()
	{
		Assert.IsGreaterThan(0, PreciseNumber.One.CompareTo(null), "Any value should sort after null");
	}

	[TestMethod]
	public void SmallValueAdditionDoesNotAllocate()
	{
		PreciseNumber left = PreciseNumber.Parse("12.5", CultureInfo.InvariantCulture);
		PreciseNumber right = PreciseNumber.Parse("3.25", CultureInfo.InvariantCulture);

		long allocated = MeasureAllocations(() =>
		{
			PreciseNumber sum = PreciseNumber.Zero;
			for (int i = 0; i < Iterations; i++)
			{
				sum = left + right;
			}

			return sum;
		});

		Assert.AreEqual(0L, allocated);
	}

	[TestMethod]
	public void SmallValueSubtractionDoesNotAllocate()
	{
		PreciseNumber left = PreciseNumber.Parse("12.5", CultureInfo.InvariantCulture);
		PreciseNumber right = PreciseNumber.Parse("3.25", CultureInfo.InvariantCulture);

		long allocated = MeasureAllocations(() =>
		{
			PreciseNumber difference = PreciseNumber.Zero;
			for (int i = 0; i < Iterations; i++)
			{
				difference = left - right;
			}

			return difference;
		});

		Assert.AreEqual(0L, allocated);
	}

	[TestMethod]
	public void SmallValueMultiplicationDoesNotAllocate()
	{
		PreciseNumber left = PreciseNumber.Parse("12.5", CultureInfo.InvariantCulture);
		PreciseNumber right = PreciseNumber.Parse("3.25", CultureInfo.InvariantCulture);

		long allocated = MeasureAllocations(() =>
		{
			PreciseNumber product = PreciseNumber.Zero;
			for (int i = 0; i < Iterations; i++)
			{
				product = left * right;
			}

			return product;
		});

		Assert.AreEqual(0L, allocated);
	}

	[TestMethod]
	public void SmallValueComparisonDoesNotAllocate()
	{
		PreciseNumber left = PreciseNumber.Parse("12.5", CultureInfo.InvariantCulture);
		PreciseNumber right = PreciseNumber.Parse("12.25", CultureInfo.InvariantCulture);

		long allocated = MeasureAllocations(() =>
		{
			int greater = 0;
			for (int i = 0; i < Iterations; i++)
			{
				if (left > right && left != right && left.CompareTo(right) > 0)
				{
					greater++;
				}
			}

			return greater;
		});

		Assert.AreEqual(0L, allocated);
	}

	// Adding or subtracting zero needs no exponent alignment, so a huge exponent must cost nothing
	// (ktsu-dev/PreciseNumber#137). Aligning used to build a significand with exponent + 1 digits,
	// which ran out of memory at 1e2000000000.
	[TestMethod]
	public void AddingZeroToAHugeExponentReturnsTheOtherOperand()
	{
		PreciseNumber huge = PreciseNumber.Parse("1e2000000000", CultureInfo.InvariantCulture);
		PreciseNumber negativeHuge = -huge;

		Assert.AreEqual(huge, huge + PreciseNumber.Zero);
		Assert.AreEqual(huge, PreciseNumber.Zero + huge);
		Assert.AreEqual(huge, default(PreciseNumber) + huge);
		Assert.AreEqual(huge, huge - PreciseNumber.Zero);
		Assert.AreEqual(negativeHuge, PreciseNumber.Zero - huge);
		Assert.AreEqual(huge, PreciseNumber.Zero - negativeHuge);
	}

	[TestMethod]
	public void AddingZeroToATinyExponentReturnsTheOtherOperand()
	{
		PreciseNumber tiny = PreciseNumber.Parse("-3e-2000000000", CultureInfo.InvariantCulture);

		Assert.AreEqual(tiny, tiny + PreciseNumber.Zero);
		Assert.AreEqual(tiny, PreciseNumber.Zero + tiny);
		Assert.AreEqual(tiny, tiny - PreciseNumber.Zero);
		Assert.AreEqual(-tiny, PreciseNumber.Zero - tiny);
	}

	[TestMethod]
	public void AddingZeroToALargeExponentDoesNotAllocate()
	{
		PreciseNumber large = PreciseNumber.Parse("1e300000", CultureInfo.InvariantCulture);

		// One round rather than Iterations: without the short circuit each operation takes about a second.
		long allocated = MeasureAllocations(() =>
		{
			PreciseNumber result = large + PreciseNumber.Zero;
			result = PreciseNumber.Zero + result;
			result -= PreciseNumber.Zero;
			return PreciseNumber.Zero - result;
		});

		Assert.AreEqual(0L, allocated);
	}

	/// <summary>
	/// Runs an operation once to warm it up, so that JIT compilation and one-off static
	/// initialization are not counted, then reports what a second run allocates.
	/// </summary>
	private static long MeasureAllocations<T>(Func<T> operation)
	{
		_ = operation();

		long before = GC.GetAllocatedBytesForCurrentThread();
		_ = operation();
		return GC.GetAllocatedBytesForCurrentThread() - before;
	}
}
