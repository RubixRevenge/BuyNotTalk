Scriptname BNT001_MatiasPlayerAliasScript extends ReferenceAlias

; Constant master-owned forms. Do not modify these source records.
Quest Property DialogueFCNeon Auto Const Mandatory
Location Property CityNeonLocation Auto Const Mandatory

Event OnAliasInit()
    RegisterReadinessEvents()
    TryApplyMerchantStages()
EndEvent

Event OnPlayerLoadGame()
    RegisterReadinessEvents()
    TryApplyMerchantStages()
EndEvent

Event Actor.OnLocationChange(Actor akSender, Location akOldLoc, Location akNewLoc)
    ; TryApplyMerchantStages uses IsInLocation, which includes Neon child locations.
    TryApplyMerchantStages()
EndEvent

Event Quest.OnQuestStarted(Quest akSender)
    If akSender == DialogueFCNeon
        TryApplyMerchantStages()
    EndIf
EndEvent

Function RegisterReadinessEvents()
    RegisterForRemoteEvent(Game.GetPlayer(), "OnLocationChange")
    RegisterForRemoteEvent(DialogueFCNeon, "OnQuestStarted")
EndFunction

Function TryApplyMerchantStages()
    Actor playerRef = Game.GetPlayer()
    If !playerRef.IsInLocation(CityNeonLocation)
        Return
    EndIf

    If !DialogueFCNeon.IsRunning()
        Return
    EndIf

    ; BNT-FOMOD-BEGIN:Boone
    ; Stage 100 completes Boone's greeting only. Stage 101 records a completed Sky Suite purchase.
    ; MQ105 payment stages and RI02 persuasion/bribe stages are separate quest states.
    If !DialogueFCNeon.GetStageDone(100)
        Debug.Trace("BNT003: Boone eligibility met; requesting DialogueFCNeon stage 100.")
        If DialogueFCNeon.SetStage(100)
            Debug.Trace("BNT003: DialogueFCNeon stage 100 set successfully.")
        Else
            Debug.Trace("BNT003: DialogueFCNeon stage 100 request failed.")
        EndIf
    EndIf
    ; BNT-FOMOD-END:Boone
    ; BNT-FOMOD-BEGIN:Tevin
    ; Stage 470 ends Tevin's greeting. Stage 475 is his separate dialogue-controlled quest acceptance.
    If !DialogueFCNeon.GetStageDone(470)
        Debug.Trace("BNT004: Tevin eligibility met; requesting DialogueFCNeon stage 470.")
        If DialogueFCNeon.SetStage(470)
            Debug.Trace("BNT004: DialogueFCNeon stage 470 set successfully.")
        Else
            Debug.Trace("BNT004: DialogueFCNeon stage 470 request failed.")
        EndIf
    EndIf
    ; BNT-FOMOD-END:Tevin
    ; BNT-FOMOD-BEGIN:Frank
    ; Stage 190 ends Frank's greeting. Stages 191/192 preserve optional Styx/history dialogue;
    ; stage 195 is the voluntary Bare Metal acceptance and must remain dialogue-controlled.
    If !DialogueFCNeon.GetStageDone(190)
        Debug.Trace("BNT005: Frank eligibility met; requesting DialogueFCNeon stage 190.")
        If DialogueFCNeon.SetStage(190)
            Debug.Trace("BNT005: DialogueFCNeon stage 190 set successfully.")
        Else
            Debug.Trace("BNT005: DialogueFCNeon stage 190 request failed.")
        EndIf
    EndIf
    ; BNT-FOMOD-END:Frank
    ; BNT-FOMOD-BEGIN:Kolman
    ; Stage 310 ends Kolman's introductory flavor dialogue. It is independent
    ; of his later Jaylen Price toggle (312) and RAD03 quest offer (315).
    If !DialogueFCNeon.GetStageDone(310)
        Debug.Trace("BNT002: Kolman eligibility met; requesting DialogueFCNeon stage 310.")
        If DialogueFCNeon.SetStage(310)
            Debug.Trace("BNT002: DialogueFCNeon stage 310 set successfully.")
        Else
            Debug.Trace("BNT002: DialogueFCNeon stage 310 request failed.")
        EndIf
    EndIf

    ; BNT-FOMOD-END:Kolman
    ; BNT-FOMOD-BEGIN:Matias
    If !DialogueFCNeon.GetStageDone(350)
        Debug.Trace("BNT001: Matias eligibility met; requesting DialogueFCNeon stage 350.")
        If DialogueFCNeon.SetStage(350)
            Debug.Trace("BNT001: DialogueFCNeon stage 350 set successfully.")
        Else
            Debug.Trace("BNT001: DialogueFCNeon stage 350 request failed.")
        EndIf
    EndIf
    ; BNT-FOMOD-END:Matias
EndFunction
