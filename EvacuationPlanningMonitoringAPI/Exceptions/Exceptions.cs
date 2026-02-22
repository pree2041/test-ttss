namespace EvacuationPlanningMonitoringAPI.Exceptions
{
    public class Exceptions
    {
        public class NotFoundException : Exception
        {
            public NotFoundException(string message) : base(message) { }
        }

        public class BadRequestException : Exception
        {
            public BadRequestException(string message) : base(message) { }
        }

        public class InternalServerError : Exception
        {
            public InternalServerError(string message) : base(message) { }
        }
    }
}
