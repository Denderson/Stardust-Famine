using System.Linq;
using HUD;
using UnityEngine;
using static Stardust.Enums;
using static Stardust.Enums.ConversationIDs;

namespace Stardust.Anchors;

public class AnchorBehavior : Conversation.IOwnAConversation
{
    public class Stage : ExtEnum<Stage>
    {
        public static Stage Idle = new("Idle", register: true);

        public static Stage Noticed = new("Noticed", register: true);

        public static Stage Talking = new("Talking", register: true);

        public static Stage Pause = new("Pause", register: true);

        public static Stage Disappear = new("Disappear", register: true);

        public Stage(string value, bool register = false)
            : base(value, register)
        {
        }
    }

    public Anchor owner;

    public int onScreenCounter;

    public const int noticePlayerDelay = 60;

    public const int speakDelay = 100;

    public const int disappearDelay = 160;

    public Stage stage = Stage.Idle;

    public int timeInStage;

    public AnchorConversation conversation;

    public bool Vanish => stage == Stage.Disappear;

    public bool NoticedPlayer => stage != Stage.Idle;

    public RainWorld rainWorld => owner.room.game.rainWorld;

    public bool IsOnScreen
    {
        get
        {
            int num = owner.room.CameraViewingPoint(owner.targetPos);
            foreach (var camera in owner.room.game.cameras)
                if (camera.room == owner.room && camera.currentCameraPosition == num)
                    return true;
            return false;
        }
    }

    public bool AnyCameraInRoom => owner.room.game.cameras.Any(e => e.room == owner.room);

    public DialogBox DialogBox
    {
        get
        {
            if (conversation != null)
            {
                return conversation.dialogBox;
            }
            HUD.HUD hud = owner.room.game.cameras[0].hud;
            if (hud.dialogBox == null)
            {
                hud.InitDialogBox();
            }
            return hud.dialogBox;
        }
    }

    public AnchorBehavior(Anchor owner)
    {
        this.owner = owner;
    }

    public void Update()
    {
        timeInStage++;
        conversation?.Update();

        if (stage == Stage.Idle)
        {
            if (IsOnScreen)
            {
                onScreenCounter++;
            }
            else
            {
                onScreenCounter = 0;
            }
            if (onScreenCounter > noticePlayerDelay)
            {
                NextStage();
            }
        }
        else if (stage == Stage.Noticed)
        {
            if (timeInStage > speakDelay)
            {
                StartMonologue();
                NextStage();
            }
        }
        else if (stage == Stage.Talking)
        {
            if (!AnyCameraInRoom)
            {
                //owner.StopSpeaking();
                Cleanup();
                stage = Stage.Idle;
                onScreenCounter = 0;
                timeInStage = 0;
            }
            else if (conversation == null || conversation.slatedForDeletion)
            {
                Cleanup();
                NextStage();
            }
        }
        else if (stage == Stage.Pause)
        {
            if (timeInStage > disappearDelay)
            {
                NextStage();
            }
        }
    }

    public void Cleanup()
    {
        if (conversation != null)
        {
            conversation.ClearExtraBoxes();
            conversation.Destroy();
            conversation = null;
        }
    }

    public Conversation.ID GetConversationID()
    {
        return owner.Data.type switch
        {
            AnchorID.Deeperspace => deeperspaceAnchor,
            AnchorID.Ripplespace => ripplespaceAnchor,
            AnchorID.Carnalplane => carnalplaneAnchor,
            AnchorID.Karmaspace => karmaspaceAnchor,
            AnchorID.Mindspace => mindspaceAnchor,
            AnchorID.Weaverspace => weaverspaceAnchor,
            AnchorID.Interstice => intersticeAnchor,
            _ => null,
        };
    }

    public void StartMonologue()
    {
        conversation = new AnchorConversation(this, GetConversationID(), DialogBox);
        //owner.Speak(conversation.Voiceline);
    }

    public void StartVanish()
    {
        owner.StartDeactivate();
    }

    public virtual string ReplaceParts(string s)
    {
        return s;
    }

    public virtual void SpecialEvent(string eventName)
    {
    }

    public void NextStage()
    {
        if (stage == Stage.Idle)
        {
            stage = Stage.Noticed;
        }
        else if (stage == Stage.Noticed)
        {
            stage = Stage.Talking;
        }
        else if (stage == Stage.Talking)
        {
            stage = Stage.Pause;
        }
        else if (stage == Stage.Pause)
        {
            stage = Stage.Disappear;
        }
        else
        {
            return;
        }
        timeInStage = 0;
    }
}