using Chift.Exercise.Shared.Models;
using System;
using System.Data;

namespace Chift.Exercise.Shared.Contracts
{
    /// <summary>
    /// Stands in for a real COM-visible legacy accounting SDK. Do not modify this interface.
    ///
    /// You are not implementing this interface - a concrete implementation is provided
    /// and wired up for you. You are consuming it.
    /// </summary>
    public interface ILegacyAccountingConnector : IDisposable
    {
		/// <summary>
		/// Opens a raw ADO.NET-compatible connection for read access against the shared accounting database.
		/// </summary>
		/// <remarks>Caller owns disposal of the returned connection.</remarks>
		IDbConnection OpenConnection();

		/// <summary>
		/// Creates an invoice via the legacy engine's internal business rules (numbering, ledger postings, etc).
		/// </summary>
		/// <returns>Returns the legacy-assigned invoice ID.</returns>
		int CreateInvoice(LegacyInvoiceWriteModel invoice);
    }
}
