using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Ohmar's placeholder animations accompany instruction; they never create evidence.</summary>
    public sealed class HubWorkshopTutor : MonoBehaviour
    {
        IHubTrainingSession session;
        Animator animator;
        TrainingStage previousStage;
        int previousLesson;
        string previousLearner;
        public void Initialize(IHubTrainingSession source, Animator actor)
        {
            session=source; animator=actor;
            previousStage=session.Stage; previousLesson=session.Lesson; previousLearner=session.LearnerId;
            session.Changed+=Refresh; Refresh();
        }
        void Refresh()
        {
            if(animator!=null && animator.runtimeAnimatorController!=null && animator.isActiveAndEnabled) {
                bool talk=session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Teaching || session.Stage==TrainingStage.Demonstration || session.Stage==TrainingStage.WorkstationRehearsal || session.Stage==TrainingStage.SafetyPractice;
                animator.SetBool("Talk",talk);
                if(previousLearner==session.LearnerId && previousStage==TrainingStage.Practice && session.Lesson>previousLesson)
                    animator.SetTrigger("Acknowledge");
            }
            previousStage=session.Stage; previousLesson=session.Lesson; previousLearner=session.LearnerId;
        }
        void OnEnable() { if(session!=null) Refresh(); }
        void OnDestroy() { if(session!=null) session.Changed-=Refresh; }
    }
}
