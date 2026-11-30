namespace Inventario.Domain.Movements
{
    public sealed class InventoryMovement
    {
        private InventoryMovement()
        {
        }
        public long Id { get; private set; }
        public int ProductId { get; private set; }
        public MovementType Type { get; private set; }
        public int Quantity { get; private set; }
        public int PreviousStock { get; private set; }
        public int ResultingStock { get; private set; }
        public string? Reason { get; private set; }
        public string? Reference { get; private set; }
        public string? User { get; private set; }
        public DateTime Date { get; private set; }
        public int StockChange => ResultingStock - PreviousStock;
    }
}
