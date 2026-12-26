using InjectionHmi.Core.Common;

namespace InjectionHmi.Core.Production;

public static class ScrapErrors
{
    public static readonly Error InvalidQuantity = new(
        "Scrap.InvalidQuantity",
        $"The quantity must be between 1 and {ManualScrapEntry.MaxQuantity}.");

    public static readonly Error InvalidReason = new(
        "Scrap.InvalidReason",
        "A scrap reason must be selected.");

    public static readonly Error MachineNotFound = new(
        "Scrap.MachineNotFound",
        "The machine does not exist.");

    public static readonly Error ExceedsGoodQuantity = new(
        "Scrap.ExceedsGoodQuantity",
        "The quantity is larger than the good parts of the active work order.");
}
