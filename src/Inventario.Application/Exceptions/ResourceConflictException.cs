namespace Inventario.Application.Exceptions
{
    public sealed class ResourceConflictException : Exception
    {
        public ResourceConflictException()
        {
        }
        public ResourceConflictException(string message)
            : base(message)
        {
        }
        public ResourceConflictException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
