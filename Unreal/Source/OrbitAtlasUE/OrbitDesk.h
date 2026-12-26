#pragma once
#include "CoreMinimal.h"
#include "Widgets/SCompoundWidget.h"
#include "Widgets/Input/SEditableTextBox.h"
#include "Dom/JsonObject.h"
#include "OrbitScene.h"

class SOrbitDesk final : public SCompoundWidget {
public:
    SLATE_BEGIN_ARGS(SOrbitDesk){}
        SLATE_ARGUMENT(FString,Directory)
    SLATE_END_ARGS()
    void Construct(const FArguments& Args);
    virtual bool SupportsKeyboardFocus() const override{return true;}
    virtual void Tick(const FGeometry&,double,float) override;
    virtual int32 OnPaint(const FPaintArgs&,const FGeometry&,const FSlateRect&,FSlateWindowElementList&,int32,const FWidgetStyle&,bool) const override;
    virtual FReply OnMouseButtonDown(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseButtonUp(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseMove(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseWheel(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnKeyDown(const FGeometry&,const FKeyEvent&) override;
    virtual void OnMouseLeave(const FPointerEvent&) override;
    virtual void OnMouseCaptureLost(const FCaptureLostEvent&) override{Dragging=false;}
private:
    using Obj=TSharedPtr<FJsonObject>;
    using P=Atlas::P;
    using Paint=Atlas::Paint;
    struct Hit{float X,Y,W,H;int Code;};
    FString Directory,Notice,Question;
    Obj Data,Answer;
    int Subject=0,Tab=0,Axis=-1,Selected=0,Page=0,Pick=0,Revision=0;
    int MaxRate=0;
    uint32 OwnerPID=0;
    float Phase=0,Yaw=.46f,Pitch=.14f,Zoom=1,Elapsed=0,Poll=0,NoticeTTL=0;
    bool Dragging=false,Play=true,Started=false;
    P Pointer=P(-1,-1),Last=P(0,0);
    mutable TArray<Hit> Hits;
    mutable Atlas::Scene Field;
    TSharedPtr<SEditableTextBox> Input;
    Obj Read(const FString& Name)const;
    void Send(const FString& Action,const FString& Id=TEXT(""),const FString& Value=TEXT(""));
    void Submit();
    void Act(int Code);
    void OpenTab(int Index);
    void UpdateInput();
    void Show(const FString& Msg);
    void PollFiles();
    void Capture();
    Obj Profile()const;
    Obj Focus()const;
    static Obj Item(const Obj&,const TCHAR*,int);
    static FString Str(const Obj&,const TCHAR*);
    static double Num(const Obj&,const TCHAR*);
    static int Count(const Obj&,const TCHAR*);
    bool Over(float,float,float,float)const;
    bool Zone(float,float,float,float,int)const;
    uint32 Tone()const;
    void Button(Paint&,float,float,float,float,const FString&,int,bool=false)const;
    void Glyph(Paint&,int,P,uint32)const;
    void Frame(Paint&)const;
    void Galaxy(Paint&)const;
    void Reader(Paint&)const;
    void Advisor(Paint&)const;
    void Assessment(Paint&)const;
    void Detail(Paint&,const Obj&,float,float,float,float)const;
};
