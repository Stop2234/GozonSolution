using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Contracts
{
    public sealed record ChargeOrderResult(
    Guid EnvelopeId,       
    Guid OrderId,
    string CustomerId,
    bool Paid,
    string? RejectReason,
    DateTime CreatedUtc
);
}
