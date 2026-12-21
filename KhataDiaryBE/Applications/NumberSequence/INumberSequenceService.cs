using System.ComponentModel.Design;

namespace KhataDiary.Applications.NumberSequence;

public interface INumberSequenceService
{
    Task<string> GenerateNextAsync(
        string companyId,
        string sequenceType,
        CancellationToken ct = default);
}

// TODO: Implement a service that generates the next number in a sequence for a given company and sequence type. The implementation should ensure that the generated number is unique and follows the defined sequence rules.
//      var accountCode = await _numberSequenceService
//          .GenerateNextAsync(companyId, "ACCOUNT", ct);

//      var journalNumber = await _numberSequenceService
//          .GenerateNextAsync(companyId, "JOURNAL_VOUCHER", ct);