// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.PreciseNumber;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>
/// Provides extension methods for converting numbers to <see cref="PreciseNumber"/>.
/// </summary>
public static class PreciseNumberExtensions
{
	/// <summary>
	/// How a numeric type should be converted to a <see cref="PreciseNumber"/>.
	/// </summary>
	private enum NumberKind
	{
		Unsupported,
		PreciseNumber,
		Integer,

		/// <summary>A BCL floating point type, whose <c>"R"</c> text is known to round-trip.</summary>
		FloatingPoint,

		/// <summary>
		/// Another <see cref="IFloatingPoint{TSelf}"/>. It is asked to convert itself first, and only sent through
		/// its <c>"R"</c> text when it can't, because nothing says that text parses back.
		/// </summary>
		CustomFloatingPoint,
	}

	/// <summary>
	/// Caches the conversion strategy for a numeric type so the interface probing below only ever
	/// runs once per type rather than once per conversion.
	/// </summary>
	private static class KindOf<TInput>
		where TInput : INumber<TInput>
	{
		internal static readonly NumberKind Kind = ClassifyType(typeof(TInput));
	}

	/// <summary>
	/// Caches the conversion strategy for runtime types that do not match their static type, such as
	/// a type derived from one that already implements <see cref="INumber{TSelf}"/>.
	/// </summary>
	private static readonly ConcurrentDictionary<Type, NumberKind> RuntimeKinds = new();

	private static NumberKind ClassifyType(Type type)
	{
		if (type == typeof(PreciseNumber))
		{
			return NumberKind.PreciseNumber;
		}

		if (type == typeof(double) || type == typeof(float) || type == typeof(Half)
			|| type == typeof(decimal) || type == typeof(NFloat))
		{
			return NumberKind.FloatingPoint;
		}

		// Match the interfaces themselves, not their names: IFloatingPointConstants<T> and
		// IFloatingPointIeee754<T> both start with "IFloatingPoint", and a type can implement the first
		// without being IFloatingPoint<T>, which CreateFromFloatingPoint needs.
		if (PreciseNumber.DoesImplementGenericInterface(type, typeof(IBinaryInteger<>)))
		{
			return NumberKind.Integer;
		}

		return PreciseNumber.DoesImplementGenericInterface(type, typeof(IFloatingPoint<>))
			? NumberKind.CustomFloatingPoint
			: NumberKind.Unsupported;
	}

	private static NumberKind ClassifyInput<TInput>(TInput input)
		where TInput : INumber<TInput>
	{
		NumberKind kind = KindOf<TInput>.Kind;

		// Reference types can be passed as a base type, in which case the runtime type is what
		// decides. Value types always match their static type, so this never boxes for them.
		return kind == NumberKind.Unsupported && !typeof(TInput).IsValueType
			? RuntimeKinds.GetOrAdd(input.GetType(), static t => ClassifyType(t))
			: kind;
	}

	/// <summary>
	/// Converts the input number to a <see cref="PreciseNumber"/>.
	/// </summary>
	/// <typeparam name="TInput">The type of the input number.</typeparam>
	/// <param name="input">The input number to convert.</param>
	/// <returns>The converted <see cref="PreciseNumber"/>.</returns>
	/// <exception cref="NotSupportedException">Thrown when the conversion cannot be performed because the input type is not supported.</exception>
	public static PreciseNumber ToPreciseNumber<TInput>(this TInput input)
		where TInput : INumber<TInput>
	{
		// if TInput is already a PreciseNumber then just return it
		if (input is PreciseNumber alreadyPrecise)
		{
			return alreadyPrecise;
		}

		return TryCreate(input, out PreciseNumber preciseNumber)
			? preciseNumber
			: throw new NotSupportedException();
	}

	/// <summary>
	/// Tries to create a <see cref="PreciseNumber"/> from the input.
	/// </summary>
	/// <typeparam name="TInput">The type of the input number.</typeparam>
	/// <param name="input">The input number to create a <see cref="PreciseNumber"/> from.</param>
	/// <param name="preciseNumber">The created <see cref="PreciseNumber"/> if successful, otherwise zero.</param>
	/// <returns>True if the creation was successful, otherwise false.</returns>
	internal static bool TryCreate<TInput>([NotNullWhen(true)] TInput input, out PreciseNumber preciseNumber)
		where TInput : INumber<TInput>
	{
		if (input is PreciseNumber alreadyPrecise)
		{
			preciseNumber = alreadyPrecise;
			return true;
		}

		switch (ClassifyInput(input))
		{
			case NumberKind.Integer:
				preciseNumber = PreciseNumber.CreateFromInteger(input);
				return true;

			case NumberKind.FloatingPoint:
				preciseNumber = PreciseNumber.CreateFromFloatingPoint(input);
				return true;

			case NumberKind.CustomFloatingPoint:
				if (!TryCreateThroughGenericMath(input, out preciseNumber))
				{
					preciseNumber = PreciseNumber.CreateFromFloatingPoint(input);
				}

				return true;

			default:
				return TryCreateThroughGenericMath(input, out preciseNumber);
		}
	}

	/// <summary>
	/// Converts a type that is neither an integer nor a floating-point type, but may know how to become a
	/// <see cref="PreciseNumber"/> itself through <c>TryConvertToChecked</c>, as <c>ktsu.SignificantNumber</c>
	/// does.
	/// </summary>
	/// <remarks>
	/// <c>CreateChecked</c> asks <see cref="PreciseNumber"/> first and then <typeparamref name="TInput"/>,
	/// and throws <see cref="NotSupportedException"/> when neither can convert, which is read here as
	/// "unsupported". Any other exception, such as an <see cref="OverflowException"/>, is the conversion's
	/// own answer and is left to propagate, as it would from <c>CreateChecked</c>.
	/// </remarks>
	private static bool TryCreateThroughGenericMath<TInput>(TInput input, out PreciseNumber preciseNumber)
		where TInput : INumber<TInput>
	{
		try
		{
			preciseNumber = CreateChecked<PreciseNumber, TInput>(input);
			return true;
		}
		catch (NotSupportedException)
		{
			preciseNumber = default;
			return false;
		}
	}

	private static TSelf CreateChecked<TSelf, TOther>(TOther value)
		where TSelf : INumberBase<TSelf>
		where TOther : INumberBase<TOther>
		=> TSelf.CreateChecked(value);
}
