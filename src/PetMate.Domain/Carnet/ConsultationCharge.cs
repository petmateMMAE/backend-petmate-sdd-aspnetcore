namespace PetMate.Domain.Carnet;

/// <summary>Forma de pago registrada. PetMate no procesa pagos: solo anota cómo pagó el dueño de la mascota al negocio.</summary>
public enum PaymentMethod
{
    Cash = 1,
    Transfer = 2,
}

/// <summary>Qué se cobra en un renglón.</summary>
public enum ChargeKind
{
    Service = 1,
    Vaccine = 2,
    Medicine = 3,
}

/// <summary>Renglón tal como llega del cliente. Los precios van en centavos enteros: nunca decimales.</summary>
public sealed record ChargeLineDetails(string? Concept, string? Kind, long? UnitPriceCents, int? Quantity)
{
    public bool IsValid()
        => HealthRecord.IsValidText(Concept, ConsultationCharge.MaxConceptLength, required: true)
            && Enum.TryParse<ChargeKind>(Kind, ignoreCase: true, out var kind) && Enum.IsDefined(kind)
            && UnitPriceCents is >= 0 and <= ConsultationCharge.MaxUnitPriceCents
            && Quantity is >= 1 and <= ConsultationCharge.MaxQuantity;
}

/// <summary>Cobro de una consulta: renglones, tasa de impuesto en puntos base (1600 = 16 %) y forma de pago.</summary>
public sealed record ChargeDetails(IReadOnlyList<ChargeLineDetails>? Lines, int? TaxBasisPoints, string? PaymentMethod)
{
    public bool IsValid()
        => Lines is { Count: >= 1 and <= ConsultationCharge.MaxLines } lines && lines.All(l => l is not null && l.IsValid())
            && (TaxBasisPoints ?? 0) is >= 0 and <= ConsultationCharge.MaxBasisPoints
            && Enum.TryParse<PaymentMethod>(PaymentMethod, ignoreCase: true, out var method) && Enum.IsDefined(method);
}

public sealed record ChargeLine(string Concept, ChargeKind Kind, long UnitPriceCents, int Quantity)
{
    public long TotalCents => UnitPriceCents * Quantity;
}

/// <summary>
/// Cobro ya guardado. Subtotal, impuesto y total los calcula el servidor, no el cliente. El impuesto se suma al subtotal
/// y se redondea una sola vez al centavo (la mitad sube), igual que la app.
/// </summary>
public sealed record ConsultationCharge(IReadOnlyList<ChargeLine> Lines, int TaxBasisPoints, PaymentMethod PaymentMethod)
{
    public const int MaxLines = 30;
    public const int MaxQuantity = 1000;
    public const int MaxConceptLength = 100;
    public const int MaxBasisPoints = 10_000;
    public const long MaxUnitPriceCents = 100_000_000;

    public long SubtotalCents => Lines.Sum(l => l.TotalCents);

    public long TaxCents => (SubtotalCents * TaxBasisPoints + (MaxBasisPoints / 2)) / MaxBasisPoints;

    public long TotalCents => SubtotalCents + TaxCents;

    internal static ConsultationCharge From(ChargeDetails d)
        => new(
            [.. d.Lines!.Select(l => new ChargeLine(l.Concept!.Trim(), Enum.Parse<ChargeKind>(l.Kind!, ignoreCase: true), l.UnitPriceCents!.Value, l.Quantity!.Value))],
            d.TaxBasisPoints ?? 0,
            Enum.Parse<PaymentMethod>(d.PaymentMethod!, ignoreCase: true));
}
