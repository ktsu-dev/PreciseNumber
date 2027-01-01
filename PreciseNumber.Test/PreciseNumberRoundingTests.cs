// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber.Test;

[TestClass]
public class PreciseNumberRoundingTests
{
	[TestMethod]
	public void RoundMatchesDecimalForEveryMode()
	{
		decimal[] values = [-3.5m, -2.5m, -1.251m, -1.25m, -1.249m, -0.01m, 0m, 0.01m, 1.249m, 1.25m, 1.251m, 2.5m, 3.5m, 9.999m, 100m];
		foreach (decimal value in values)
		{
			PreciseNumber number = value.ToPreciseNumber();
			for (int digits = 0; digits <= 3; digits++)
			{
				foreach (MidpointRounding mode in Enum.GetValues<MidpointRounding>())
				{
					PreciseNumber expected = decimal.Round(value, digits, mode).ToPreciseNumber();
					Assert.AreEqual(expected, number.Round(digits, mode), $"{value}, {digits}, {mode}");
					Assert.AreEqual(expected, PreciseNumber.Round(number, digits, mode));
				}

				Assert.AreEqual(decimal.Round(value, digits, MidpointRounding.AwayFromZero).ToPreciseNumber(), number.Round(digits));
			}

			Assert.AreEqual(decimal.Floor(value).ToPreciseNumber(), number.Floor());
			Assert.AreEqual(decimal.Ceiling(value).ToPreciseNumber(), number.Ceiling());
			Assert.AreEqual(decimal.Truncate(value).ToPreciseNumber(), number.Truncate());
		}
	}

	[TestMethod]
	public void DirectedRoundingUsesTheRequestedPlace()
	{
		Assert.AreEqual((-1.3m).ToPreciseNumber(), (-1.21m).ToPreciseNumber().Floor(1));
		Assert.AreEqual((-1.2m).ToPreciseNumber(), (-1.29m).ToPreciseNumber().Ceiling(1));
		Assert.AreEqual((-1.2m).ToPreciseNumber(), (-1.29m).ToPreciseNumber().Truncate(1));
		Assert.AreEqual(1.3m.ToPreciseNumber(), 1.21m.ToPreciseNumber().Ceiling(1));
		Assert.AreEqual(1.2m.ToPreciseNumber(), 1.29m.ToPreciseNumber().Floor(1));
		Assert.AreEqual(1.2m.ToPreciseNumber(), 1.29m.ToPreciseNumber().Truncate(1));

		// The requested place lies far beyond the most significant digit.
		Assert.AreEqual(1000.ToPreciseNumber(), 0.001m.ToPreciseNumber().Ceiling(-3));
		Assert.AreEqual((-1000).ToPreciseNumber(), (-0.001m).ToPreciseNumber().Floor(-3));
		Assert.AreEqual(PreciseNumber.Zero, PreciseNumber.One.Truncate(int.MinValue));
		Assert.ThrowsExactly<OverflowException>(() => PreciseNumber.One.Ceiling(int.MinValue));
	}

	[TestMethod]
	public void InvalidModeIsRejectedEvenWhenNoRoundingIsNeeded()
	{
		Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PreciseNumber.One.Round(0, (MidpointRounding)99));
	}
}
