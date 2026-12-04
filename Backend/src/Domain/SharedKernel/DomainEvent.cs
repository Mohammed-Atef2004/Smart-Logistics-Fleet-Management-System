using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.SharedKernel
{

    public abstract record DomainEvent:INotification
    {
        // init (not get-only) so the outbox serializer can restore the original
        // identity/timestamp when the event is replayed by the background worker.
        public Guid Id { get; init; } = Guid.NewGuid();
        public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    }


}
