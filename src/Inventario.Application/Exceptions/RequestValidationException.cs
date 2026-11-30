namespace Inventario.Application.Exceptions
{
    public sealed class RequestValidationException : Exception
    {
        public RequestValidationException()
            : this(new Dictionary<string, string[]>())
        {
        }
        public RequestValidationException(string message)
            : base(message)
        {
            Errors = new Dictionary<string, string[]>();
        }
        public RequestValidationException(string message, Exception innerException)
            : base(message, innerException)
        {
            Errors = new Dictionary<string, string[]>();
        }
        public RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
            : base(UserMessages.InvalidRequest)
        {
            Errors = errors;
        }
        public IReadOnlyDictionary<string, string[]> Errors { get; }
    }
}
