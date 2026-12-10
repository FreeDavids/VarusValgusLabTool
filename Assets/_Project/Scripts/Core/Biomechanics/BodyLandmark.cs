namespace VarusValgus.Core
{
    /// <summary>
    /// Body landmarks used by the biomechanical analysis, independent of any pose model.
    /// </summary>
    /// <remarks>
    /// Left/Right refer to the subject's anatomical side. The Pose layer maps its
    /// model-specific indices (e.g. BlazePose's 33 points) onto this enum, so Core
    /// does not depend on the pose estimator. Values must stay contiguous from 0
    /// because <see cref="PoseFrame"/> uses them as array indices.
    /// </remarks>
    public enum BodyLandmark
    {
        LeftShoulder = 0,
        RightShoulder = 1,
        LeftHip = 2,
        RightHip = 3,
        LeftKnee = 4,
        RightKnee = 5,
        LeftAnkle = 6,
        RightAnkle = 7,
        LeftHeel = 8,
        RightHeel = 9,
        LeftFootIndex = 10,
        RightFootIndex = 11
    }
}
