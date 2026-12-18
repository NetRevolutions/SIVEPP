namespace Jarasoft.Contracts.OrderProcessing;

/// <summary>Solicitud de validación y cálculo de una orden (API principal → servicio interno).</summary>
public sealed record ProcessOrderRequest(IReadOnlyList<ProcessOrderItem> Items);

public sealed record ProcessOrderItem(int ProductId, int Quantity);
