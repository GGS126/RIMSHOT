using UnityEngine;

namespace Rimshot
{
    // Pose history uses song time; the music transport remains the only performance clock.
    public sealed class LiftGesture : MonoBehaviour
    {
        [SerializeField, Range(.1f,.6f)] private float holdSeconds=.25f;
        [SerializeField] private float minimumRelativeHeight=-.25f;
        [SerializeField] private float maximumRelativeHeight=.20f;
        [SerializeField, Min(.1f)] private float maximumReach=.9f;
        [SerializeField, Min(.1f)] private float minimumDownSpeed=1.5f;
        private TrackedPose head,left,right;
        private int group=-1;
        private double previousTime=double.NaN;
        private double held;
        private bool simulated;
        public bool Ready { get; private set; }
        public float Progress => Mathf.Clamp01((float)(held / Mathf.Max(.1f,holdSeconds)));

        private void Awake()
        {
            foreach(var pose in FindObjectsByType<TrackedPose>(FindObjectsSortMode.None))
                switch(pose.TrackingSource)
                {
                    case TrackedPose.Source.Head: head=pose; break;
                    case TrackedPose.Source.LeftHand: left=pose; break;
                    case TrackedPose.Source.RightHand: right=pose; break;
                }
        }
        private void OnDisable()=>ResetGesture();
        public void ResetGesture(){group=-1;previousTime=double.NaN;held=0;Ready=false;simulated=false;}
        public bool IsComfortPose(Vector3 headPosition,Vector3 forward,Vector3 leftPosition,Vector3 rightPosition)
        {
            forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.5f)return false;
            var side=Vector3.Cross(Vector3.up,forward);
            bool Valid(Vector3 hand)
            {
                var d=hand-headPosition;float depth=Vector3.Dot(d,forward);
                return float.IsFinite(d.x)&&float.IsFinite(d.y)&&float.IsFinite(d.z)&&
                    d.y>=minimumRelativeHeight&&d.y<=maximumRelativeHeight&&depth>=.10f&&depth<=maximumReach&&
                    Mathf.Abs(Vector3.Dot(d,side))<=.65f;
            }
            return Valid(leftPosition)&&Valid(rightPosition)&&
                Vector3.Dot(leftPosition-headPosition,side)<=-.06f&&Vector3.Dot(rightPosition-headPosition,side)>=.06f&&
                (leftPosition-rightPosition).sqrMagnitude>=.12f*.12f;
        }
        public void Tick(int id,double target,double now,bool playing,double lateWindow)
        {
            bool tracked=head!=null&&left!=null&&right!=null&&head.IsTracked&&left.IsTracked&&right.IsTracked;
            bool pose=tracked&&IsComfortPose(head.transform.position,head.transform.forward,left.transform.position,right.transform.position);
            bool mock=false;
#if UNITY_EDITOR
            mock=UnityEngine.InputSystem.Keyboard.current?.vKey.isPressed==true;
            if(mock){tracked=true;pose=true;}
#endif
            Sample(id,target,now,playing,tracked,pose,mock,lateWindow);
        }
        public void Sample(int id,double target,double now,bool playing,bool tracked,bool pose,bool mock,double lateWindow=.15d)
        {
            if(id<0||!double.IsFinite(now)||now>target+lateWindow){ResetGesture();return;}
            if(id!=group){ResetGesture();group=id;}
            if(!tracked){held=0;Ready=false;previousTime=double.NaN;return;}
            if(!playing){previousTime=double.NaN;return;}
            double dt=double.IsNaN(previousTime)?0:now-previousTime;previousTime=now;
            if(dt<0){held=0;Ready=false;dt=0;}
            if(simulated!=mock){held=0;Ready=false;simulated=mock;dt=0;}
            if(Ready)return; // Retain readiness while lowering both sticks for the strike.
            if(!pose||dt>.12d){held=0;return;}
            held+=dt;
            if(held+1e-6>=holdSeconds)Ready=true;
        }
        public bool CanScore(int id,DrumHand expected,DrumHit hit)
        {
            if(!Ready||id!=group||hit.Hand!=expected||!float.IsFinite(hit.Speed)||hit.Speed<minimumDownSpeed||hit.Speed>8f)return false;
#if UNITY_EDITOR
            if(simulated)return hit.SimulatedMotion;
#endif
            return head!=null&&left!=null&&right!=null&&head.IsTracked&&left.IsTracked&&right.IsTracked&& !hit.SimulatedMotion&&hit.MotionValid;
        }
    }
}
