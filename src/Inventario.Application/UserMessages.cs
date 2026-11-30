namespace Inventario.Application
{
    public static class UserMessages
    {
        public const string InvalidRequest = "La solicitud no es válida.";
        public const string DuplicateRecord = "Ya existe un registro con esos datos.";
        public const string InvalidReference = "La operación hace referencia a un registro que no existe o que tiene dependencias.";
        public static string CategoryNotFound(int id) => $"No existe la categoría con Id {id}.";
        public static string CategoryNameTaken(string name) => $"Ya existe una categoría con el nombre '{name}'.";
        public static string CategoryHasActiveProducts(string name) =>
            $"La categoría '{name}' tiene productos activos: desactívelos o cámbielos de categoría antes de desactivarla.";
        public static string ProductNotFound(int id) => $"No existe el producto con Id {id}.";
        public static string ProductSkuTaken(string sku) => $"Ya existe un producto con el SKU '{sku}'.";
        public static string ProductCategoryNotFound(int categoryId) => $"La categoría {categoryId} indicada para el producto no existe.";
        public static string ProductCategoryInactive(string name) =>
            $"La categoría '{name}' está inactiva: no admite productos activos.";
        public static string MovementNotFound(long id) => $"No existe el movimiento de inventario con Id {id}.";
    }
}
