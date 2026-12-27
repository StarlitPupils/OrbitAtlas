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
    void RequestClose();
    bool ParkForTray();
    void ResumeView();
    void ChangeScale(int percent);
    void SetSheetSize();
    void PresentationMode(bool on);
    float PaperZoom()const;
    void ResizeType(const FGeometry& geometry,double now);
    void RefreshType();
    float ReadBoost=1.f,PendingBoost=1.f;
    double LastResize=0;
    bool Normalized=false,PlayingLinks=false;
    float UiScale=1;
    double LastInteraction=0;
    float Quiet=0;
    float ToolbarHeight=108;
    FString Rating(const TSharedPtr<FJsonObject>& Item)const;
    virtual bool SupportsKeyboardFocus() const override{return true;}
    virtual void Tick(const FGeometry&,double,float) override;
    virtual int32 OnPaint(const FPaintArgs&,const FGeometry&,const FSlateRect&,FSlateWindowElementList&,int32,const FWidgetStyle&,bool) const override;
    virtual FReply OnMouseButtonDown(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseButtonUp(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseMove(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnMouseWheel(const FGeometry&,const FPointerEvent&) override;
    virtual FReply OnPreviewKeyDown(const FGeometry&,const FKeyEvent&) override;
    virtual FReply OnKeyDown(const FGeometry&,const FKeyEvent&) override;
    virtual void OnMouseLeave(const FPointerEvent&) override;
    virtual void OnMouseCaptureLost(const FCaptureLostEvent&) override{Dragging=false;Panning=false;}
private:
    using Obj=TSharedPtr<FJsonObject>;
    using P=Atlas::P;
    using Paint=Atlas::Paint;
    struct Hit{float X,Y,W,H;int Code;};
    FString Directory,Notice,Question;
    Obj Data,Answer,Sheet,Graph;
    TSharedPtr<class SScrollBox> Rows;
    TSharedPtr<class SBox> Paper;
    TSharedPtr<class SScaleBox> Scale;
    TMap<FString,FString> Values;
    TMap<FString,TWeakPtr<SWidget>> Editors;
    TMap<FString,float> Offsets;
    Obj PreviewCell;
    TSharedPtr<class STextBlock> PreviewTitle,PreviewDetail;
    TSharedPtr<class SProgressBar> PreviewMeter;
    void UpdatePreview(const Obj& result=Obj());
    void ClearPreview();
    FButtonStyle Secondary,Primary,Warning;
    FEditableTextBoxStyle TextField;
    float Idle=0,AutoRefresh=0;
    mutable Atlas::VertexBuffer Mesh;
    int PreviousTab=0,MaxFPS=45,Serial=0,Pending=0;
    float Waiting=0,GraphScale=1;
    bool Panning=false,PanMoved=false,HasDraft=false;
    P GraphPan=P(0,0),Anchor=P(0,0);
    struct Edge {P A,B,C,D;int Style;};
    struct Node {P Pos,Size;FString Title,Sub;int Action,Style;float Score;};
    TArray<Edge> Edges;
    TArray<Node> Nodes;
    FString ChartType;
    void InitializeStudio();
    void ReplaceSheet(const Obj& Next);
    void BuildRows();
    void ReadChart();
    void DrawChart(Paint& Brush)const;
    FIntPoint RestoredSize=FIntPoint(0,0);
    bool IsBorderless()const;
    void Windowed();
    void ToggleBorderless();
    void ChangeResolution(int Width,int Height);
    void SubmitSheet(int ID);
    void ReturnFromSheet();
    void ClearSheet();
    void ApplySettings();
    bool OverChart()const;
    void ChartZoom(float Factor);
    int Subject=0,Tab=0,Axis=-1,Selected=0,Page=0,Pick=0,Revision=0;
    int MaxRate=0;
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
