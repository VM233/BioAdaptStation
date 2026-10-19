namespace BioAdaptStation.Domain
{
    public readonly struct SwapCommand
    {
        public CellPosition From { get; }
        public CellPosition To { get; }
        public SwapCommand(CellPosition from, CellPosition to) { From = from; To = to; }
    }
}
