using UnityEngine;

public class DoorTrigger : StageTrigger
{

    public Door door;

    public enum DoorTriggerType
    {
        Open,
        Close
    }
    public DoorTriggerType triggerType = DoorTriggerType.Open;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
    }

    protected override void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {   
            base.OnTriggerEnter(other);
            if (triggerType == DoorTriggerType.Open)
                door.OpenDoor();
            else
                door.CloseDoor();            
        }
    }
}
