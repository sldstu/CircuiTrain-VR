using System.Collections.Generic;
using CircuiTrain.Graph;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// What the board station needs from the fixture it works on: where each screw and wire end
    /// is, how to show a replayed <see cref="WiringBoard"/>, and how to frame the work. Location 1's
    /// lamp trainer (<see cref="WorkshopWiringBoard"/>) and Location 2's outlets
    /// (<see cref="HouseOutletFixture"/>) both implement it, so every gesture, meter reading and
    /// recorded action is shared.
    /// </summary>
    public interface IBoardFixture
    {
        Transform Root { get; }
        /// <summary>The screw head (or, for a wire end not on a screw, its tip) in world space.</summary>
        Vector3 TerminalPosition(BoardPoint point);
        /// <summary>Where a tool grips this wire end right now.</summary>
        Vector3 WireEndPosition(BoardPoint point);
        /// <summary>Where a loose wire end lies when it is not on a screw.</summary>
        Vector3 RestPosition(BoardPoint point);
        /// <summary>Along a loose wire end, from its insulation toward its tip.</summary>
        Vector3 WireDirection(BoardPoint point);
        /// <summary>The highlightable part at a point.</summary>
        Transform PointTarget(BoardPoint point);
        /// <summary>
        /// The working frame at a point: +Y out of the screw head toward the hand, +Z along the
        /// work (the way insulation is pulled off). Held tools and hook arrows use it.
        /// </summary>
        Quaternion WorkFrame(BoardPoint point);
        /// <summary>The way a meter probe comes in to this point: out of the surface, toward the hand.</summary>
        Vector3 ProbeApproach(BoardPoint point);
        Transform BreakerTarget { get; }
        Vector3 BreakerPosition { get; }
        /// <summary>A surface the meter can rest on beside the work.</summary>
        Bounds SupportBounds { get; }
        void Apply(WiringBoard state,bool force=false);
        void PreviewStrip(BoardPoint point,float pull);
        /// <summary>Shows wire end <paramref name="end"/> being wrapped round <paramref name="screw"/> by the pliers.</summary>
        void PreviewWrap(WiringBoard state,BoardPoint end,BoardPoint screw,float degrees);
        void SetScrew(BoardPoint point,float degrees,float loose);
        /// <summary>
        /// A wire of the circuit graph as world points from its node A to node B, along the wire as it
        /// is drawn now, for showing the current. False for a wire this fixture does not show.
        /// </summary>
        bool CurrentRoute(CircuitEdge edge,List<Vector3> world);
    }
}
