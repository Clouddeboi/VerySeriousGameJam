using UnityEngine;
using UnityEngine.UI;

public class SpinButtonController : MonoBehaviour
{
    public Button SpinButton;
    public CombatStateMachine Combat;

    private void Start()
    {
        // The Image must raycast for hover, even while the button is disabled
        TooltipTarget.Attach(SpinButton.gameObject, () => new TooltipData
        {
            Description = Combat.CurrentTarget != null && !Combat.CurrentTarget.Health.IsDead
                ? "Spin the slots"
                : "Select an enemy"
        });
    }

    private void Update()
    {
        SpinButton.interactable = Combat.CurrentState == CombatState.PlayerTurn;
    }
}