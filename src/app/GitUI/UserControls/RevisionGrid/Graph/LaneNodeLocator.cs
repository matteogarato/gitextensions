namespace GitUI.UserControls.RevisionGrid.Graph;

internal interface ILaneNodeLocator
{
    (RevisionGraphRevision? revision, bool isAtNode, RevisionGraphRevision? singleChild) FindPrevNode(int rowIndex,
        int lane);
}

internal sealed class LaneNodeLocator(IRevisionGraphRowProvider revisionGraphRowProvider) : ILaneNodeLocator
{
    public static readonly (RevisionGraphRevision?, bool, RevisionGraphRevision?) NotFoundResult = (null, false, null);

    public (RevisionGraphRevision? revision, bool isAtNode, RevisionGraphRevision? singleChild) FindPrevNode(
        int rowIndex, int lane)
    {
        if (rowIndex < 0 || lane < 0)
        {
            // as unlikely as it may be...
            // don't throw, just pretend we couldn't find it
            return NotFoundResult;
        }

        IRevisionGraphRow? row = revisionGraphRowProvider.GetSegmentsForRow(rowIndex);
        if (row is null)
        {
            return NotFoundResult;
        }

        if (row.GetCurrentRevisionLane() == lane)
        {
            return (row.Revision, isAtNode: true, singleChild: null);
        }

        IEnumerable<RevisionGraphSegment> segmentsForLane = row.GetSegmentsForIndex(lane);
        if (segmentsForLane.Any())
        {
            RevisionGraphSegment firstSegment = segmentsForLane.First();
            RevisionGraphRevision firstParent = firstSegment.Parent;
#if DEBUG
            if (segmentsForLane.Any(segment => segment.Parent != firstParent))
            {
                throw new Exception("All segments for a lane should have the same parent.\n" +
                                    $"Not fulfilled for rowIndex {rowIndex} lane {lane} with {segmentsForLane.Count()} segments.");
            }
#endif
            return (firstParent, isAtNode: false, firstSegment.Child);
        }

        return NotFoundResult;
    }
}
