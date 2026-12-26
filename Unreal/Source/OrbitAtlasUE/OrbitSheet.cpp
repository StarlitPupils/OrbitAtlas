#include "OrbitDesk.h"
#include "Brushes/SlateRoundedBoxBrush.h"
#include "Widgets/Layout/SBorder.h"
#include "Widgets/Layout/SBox.h"
#include "Widgets/Layout/SScaleBox.h"
#include "Widgets/Layout/SScrollBox.h"
#include "Widgets/Notifications/SProgressBar.h"
#include "Widgets/Text/STextBlock.h"
#include "Widgets/Input/SButton.h"
#include "Widgets/Input/SMultiLineEditableTextBox.h"
#include "Widgets/SBoxPanel.h"
#include "Engine/Engine.h"
#include "GameFramework/GameUserSettings.h"
#include "Engine/GameViewportClient.h"
#include "Widgets/SWindow.h"
#include "Framework/Application/SlateApplication.h"

using namespace Atlas;

namespace {
FLinearColor Colour(uint32 c){return FLinearColor::FromSRGBColor(Ink(c));}
FButtonStyle Chip(uint32 bg,uint32 border,uint32 hover){
    FButtonStyle style;
    style.SetNormal(FSlateRoundedBoxBrush(Colour(bg),8.f,Colour(border),1.f))
         .SetHovered(FSlateRoundedBoxBrush(Colour(hover),8.f,Colour(0x70dafa),1.f))
         .SetPressed(FSlateRoundedBoxBrush(Colour(hover),8.f,Colour(0xffffff),1.f))
         .SetNormalPadding(FMargin(0)).SetPressedPadding(FMargin(0,1,0,0));
    return style;
}
}

void SOrbitDesk::InitializeStudio(){
    TextField=FCoreStyle::Get().GetWidgetStyle<FEditableTextBoxStyle>("NormalEditableTextBox");
    TextField.SetBackgroundImageNormal(FSlateRoundedBoxBrush(Colour(0x08192c),8.f,Colour(0x2d4f68),1.f))
             .SetBackgroundImageHovered(FSlateRoundedBoxBrush(Colour(0x0d2339),8.f,Colour(0x4e7ca0),1.f))
             .SetBackgroundImageFocused(FSlateRoundedBoxBrush(Colour(0x0b2237),8.f,Colour(Cyan),1.f));
    Secondary=Chip(0x11283f,0x284961,0x184561);
    Primary=Chip(0x55def1,0x70f4ff,0xb2f8ff);
    Warning=Chip(0x312335,0x724455,0x512e40);
    SAssignNew(Scale,SScaleBox).Stretch(EStretch::ScaleToFit).StretchDirection(EStretchDirection::Both)
    [
        SAssignNew(Paper,SBox).WidthOverride(1136).HeightOverride(681)
        [
            SAssignNew(Rows,SScrollBox).AllowOverscroll(EAllowOverscroll::No)
            .ScrollBarThickness(FVector2D(7,7)).ScrollBarPadding(FMargin(4,0,0,0))
        ]
    ];
    Scale->SetVisibility(EVisibility::Collapsed);
}

void SOrbitDesk::ApplySettings(){
    if(!Data)return;
    Play=Data->GetBoolField(TEXT("motion"));
    MaxFPS=FMath::Clamp(int(Num(Data,TEXT("fps"))),24,90);
    Normalized=Num(Data,TEXT("relative"))>0;
    float next=FMath::Clamp(float(Num(Data,TEXT("scale")))*.01f,.8f,1.5f);
    if(!FMath::IsNearlyEqual(next,UiScale)){
        UiScale=next;
        if(Input)Input->SetFont(FCoreStyle::GetDefaultFontStyle("Regular",FMath::RoundToInt(13.f*UiScale)));
        if(Sheet){
            if(Rows)Offsets.Add(Str(Sheet,TEXT("key")),Rows->GetScrollOffset());
            for(int i=0;i<Count(Sheet,TEXT("rows"));i++){
                auto row=Item(Sheet,TEXT("rows"),i);
                for(int j=0;j<Count(row,TEXT("cells"));j++){
                    auto field=Item(row,TEXT("cells"),j);
                    if(auto val=Values.Find(Str(field,TEXT("key"))))field->SetStringField(TEXT("text"),*val);
                }
            }
            SetSheetSize();if(Graph)ReadChart();BuildRows();
        }
        Invalidate(EInvalidateWidgetReason::Layout);
    }
}
void SOrbitDesk::ChangeScale(int percent){
    if(!Pending)Send(TEXT("scale"),TEXT(""),FString::FromInt(FMath::Clamp(percent,80,150)));
}
float SOrbitDesk::PaperZoom()const{return Graph?FMath::Min(UiScale,1.20f):UiScale;}
void SOrbitDesk::SetSheetSize(){
    const float scale=PaperZoom();
    ToolbarHeight=Graph?FMath::Max(108.f,108.f*scale):108.f;
    Paper->SetWidthOverride(1136.f/scale);
    Paper->SetHeightOverride((Graph?ToolbarHeight:681.f)/scale);
}
bool SOrbitDesk::IsBorderless()const{
    if(GEngine&&GEngine->GameViewport){
        if(auto window=GEngine->GameViewport->GetWindow())return window->GetWindowMode()!=EWindowMode::Windowed;
    }
    return false;
}
void SOrbitDesk::ToggleBorderless(){
    PresentationMode(!IsBorderless());
}
void SOrbitDesk::Windowed(){
    if(!GEngine||!GEngine->GameViewport)return;
    auto window=GEngine->GameViewport->GetWindow();
    if(!window)return;
    if(IsBorderless()&&RestoredSize.X>=800){
        ChangeResolution(RestoredSize.X,RestoredSize.Y);
        return;
    }
    const FSlateRect work=FSlateApplication::Get().GetWorkArea(window->GetRectInScreen());
    ChangeResolution(FMath::Max(960,int((work.Right-work.Left)*.82f)),FMath::Max(540,int((work.Bottom-work.Top)*.82f)));
}
void SOrbitDesk::PresentationMode(bool on){
    if(!on){Windowed();return;}
    if(!GEngine||!GEngine->GameViewport||IsBorderless())return;
    auto window=GEngine->GameViewport->GetWindow();
    auto* settings=GEngine->GetGameUserSettings();
    if(!settings||!window)return;
    if(!window->IsWindowMaximized()){
        const auto size=window->GetClientSizeInScreen();
        RestoredSize=FIntPoint(FMath::RoundToInt(size.X),FMath::RoundToInt(size.Y));
    }
    window->SetWindowMode(EWindowMode::WindowedFullscreen);
    settings->SetFullscreenMode(EWindowMode::WindowedFullscreen);
    settings->SetScreenResolution(settings->GetDesktopResolution());
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
}
void SOrbitDesk::ChangeResolution(int width,int height){
    if(!GEngine||!GEngine->GameViewport)return;
    auto* settings=GEngine->GetGameUserSettings();
    auto window=GEngine->GameViewport->GetWindow();
    if(!settings||!window||width<800||height<500)return;
    const auto work=FSlateApplication::Get().GetWorkArea(window->GetRectInScreen());
    const int ww=int(work.Right-work.Left),wh=int(work.Bottom-work.Top);
    // Always leave borderless/maximized mode, even when the pixel request stays the same.
    if(IsBorderless())window->SetWindowMode(EWindowMode::Windowed);
    if(window->IsWindowMaximized())window->Restore();
    if(ww>=960&&wh>=540){
        const float dpi=FMath::Max(1.f,window->GetDPIScaleFactor());
        width=FMath::Min(width,FMath::Max(960,ww-int(22*dpi)));
        height=FMath::Min(height,FMath::Max(540,wh-int(54*dpi)));
    }
    RestoredSize=FIntPoint(width,height);
    settings->SetFullscreenMode(EWindowMode::Windowed);
    settings->SetScreenResolution(RestoredSize);
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
    window->Resize(FVector2D(width,height));
    if(ww>0&&wh>0)window->MoveWindowTo(FVector2D(work.Left+FMath::Max(0,(ww-width-16)/2),work.Top+FMath::Max(0,(wh-height-40)/2)));
}
void SOrbitDesk::SubmitSheet(int ID){
    if(!Sheet||Pending)return;
    Offsets.Add(Str(Sheet,TEXT("key")),Rows->GetScrollOffset());
    Send(TEXT("ui"),FString::FromInt(ID));
}
void SOrbitDesk::ReturnFromSheet(){
    if(!Sheet||Pending)return;
    if(Num(Sheet,TEXT("back"))){SubmitSheet(0);return;}
    ClearSheet();Tab=PreviousTab;UpdateInput();
    FSlateApplication::Get().SetKeyboardFocus(AsShared());
    Invalidate(EInvalidateWidgetReason::Layout);
}
void SOrbitDesk::ClearSheet(){
    Panning=false;HasDraft=false;
    Edges.Reset();Nodes.Reset();Graph.Reset();Sheet.Reset();Values.Reset();Offsets.Reset();
    Rows->ClearChildren();Scale->SetVisibility(EVisibility::Collapsed);
}
void SOrbitDesk::ReplaceSheet(const Obj& next){
    if(Tab!=4){PreviousTab=Tab;Tab=4;Input->SetVisibility(EVisibility::Collapsed);}
    Sheet=next;AutoRefresh=1.f;
    HasDraft=Num(Sheet,TEXT("editing"))!=0;
    const Obj* graph=nullptr;
    Graph=Sheet->TryGetObjectField(TEXT("graph"),graph)?*graph:Obj();
    SetSheetSize();
    ReadChart();
    Scale->SetVisibility(EVisibility::Visible);
    BuildRows();
    FSlateApplication::Get().SetKeyboardFocus(AsShared());
    Invalidate(EInvalidateWidgetReason::Layout);
}

// Rows carry only typed data, never executable code or markup. Action and field
// identifiers are bound to one revision of one local view by the data service.
void SOrbitDesk::BuildRows(){
    static const FSlateRoundedBoxBrush tile(Colour(0x0c1d32),11.f,Colour(0x1e3952),1.f);
    static const FSlateRoundedBoxBrush header(Colour(0x102940),11.f,Colour(0x26516a),1.f);
    Values.Reset();
    Rows->ClearChildren();
    const int submit=Num(Sheet,TEXT("enter"));
    for(int i=0;i<Count(Sheet,TEXT("rows"));++i){
        auto row=Item(Sheet,TEXT("rows"),i);
        int tone=Num(row,TEXT("tone"));
        // Greedy wrapping keeps controls reachable at high text scales and long CJK titles.
        auto lines=SNew(SVerticalBox);
        auto bar=SNew(SHorizontalBox);
        float used=0;
        const auto measure=FSlateApplication::Get().GetRenderer()->GetFontMeasureService();
        const float available=1136.f/PaperZoom()-(tone?66.f:32.f);
        for(int j=0;j<Count(row,TEXT("cells"));++j){
            auto field=Item(row,TEXT("cells"),j);
            auto kind=Str(field,TEXT("kind")),text=Str(field,TEXT("text")),key=Str(field,TEXT("key"));
            float width=Num(field,TEXT("w"));
            int id=Num(field,TEXT("id"));
            TSharedPtr<SWidget> child;
            if(kind==TEXT("input")||kind==TEXT("memo")){
                Values.Add(key,text);
                auto changed=[this,key](const FText& value){Values.Add(key,value.ToString().Left(6000));};
                auto font=FCoreStyle::GetDefaultFontStyle("Regular",13);
                if(kind==TEXT("memo")){
                    child=SNew(SBox).HeightOverride(110)[SNew(SMultiLineEditableTextBox).Style(&TextField)
                        .Text(FText::FromString(text)).AutoWrapText(true).Font(font)
                        .Padding(FMargin(12,8)).ForegroundColor(Colour(White)).BackgroundColor(FLinearColor::White)
                        .HintText(FText::FromString(Str(field,TEXT("hint")))).OnTextChanged_Lambda(changed)];
                }else{
                    child=SNew(SBox).HeightOverride(41)[SNew(SEditableTextBox).Style(&TextField)
                        .Text(FText::FromString(text)).Font(font).Padding(FMargin(12,7))
                        .ForegroundColor(Colour(White)).FocusedForegroundColor(Colour(White))
                        .BackgroundColor(FLinearColor::White).SelectAllTextWhenFocused(true)
                        .HintText(FText::FromString(Str(field,TEXT("hint"))))
                        .OnTextChanged_Lambda(changed).OnTextCommitted_Lambda([this,submit](const FText&,ETextCommit::Type how){
                            if(how==ETextCommit::OnEnter&&submit>0)SubmitSheet(submit);
                        })];
                }
            }else if(id>0){
                bool main=kind==TEXT("main"),warning=kind==TEXT("warn");
                auto label=SNew(STextBlock).Text(FText::FromString(text)).Font(FCoreStyle::GetDefaultFontStyle("Bold",12))
                    .ColorAndOpacity(Colour(main?0x051929:warning?0xffadac:Tone())).Justification(ETextJustify::Center)
                    .AutoWrapText(false);
                child=SNew(SBox).MinDesiredHeight(39)[SNew(SButton)
                    .ButtonStyle(main?&Primary:warning?&Warning:&Secondary)
                    .HAlign(HAlign_Center).VAlign(VAlign_Center).ContentPadding(FMargin(12,7))
                    .OnClicked_Lambda([this,id](){SubmitSheet(id);return FReply::Handled();})[label]];
            }else if(kind==TEXT("meter")){
                float q=FMath::Clamp(float(Num(field,TEXT("value"))),0.f,1.f);
                child=SNew(SBox).HeightOverride(7)[SNew(SProgressBar).Percent(q).FillColorAndOpacity(Colour(Tone()))];
            }else{
                bool large=kind==TEXT("title"),small=kind==TEXT("muted"),accent=kind==TEXT("tag");
                child=SNew(STextBlock).Text(FText::FromString(text)).AutoWrapText(true)
                    .Font(FCoreStyle::GetDefaultFontStyle(large||accent?"Bold":"Regular",large?16:small?11:13))
                    .LineHeightPercentage(1.14f).ColorAndOpacity(Colour(large?White:small?Muted:accent?Tone():Soft));
            }
            const float needed=width>0?width:id>0?measure->Measure(text,FCoreStyle::GetDefaultFontStyle("Bold",12)).X+30.f:
                kind==TEXT("input")?160.f:kind==TEXT("meter")?72.f:kind==TEXT("title")?192.f:142.f;
            if(used>0&&used+12+needed>available){
                lines->AddSlot().AutoHeight().Padding(0,0,0,7)[bar];
                bar=SNew(SHorizontalBox);used=0;
            }
            const float pad=used>0?10.f:0.f;
            used+=needed+pad;
            if(width>0)bar->AddSlot().AutoWidth().VAlign(VAlign_Center).Padding(pad,0,0,0)
                [SNew(SBox).WidthOverride(width)[child.ToSharedRef()]];
            else if(id)bar->AddSlot().AutoWidth().VAlign(VAlign_Center).Padding(pad,0,0,0)[child.ToSharedRef()];
            else bar->AddSlot().FillWidth(1).VAlign(VAlign_Center).Padding(pad,0,0,0)[child.ToSharedRef()];
        }
        lines->AddSlot().AutoHeight()[bar];
        if(tone)Rows->AddSlot().Padding(0,0,4,9)[SNew(SBorder).BorderImage(tone==2?&header:&tile).Padding(FMargin(18,13))[lines]];
        else Rows->AddSlot().Padding(1,2,4,Graph?7:11)[lines];
    }
    Rows->SetScrollOffset(Num(Sheet,TEXT("reset"))?0:Offsets.FindRef(Str(Sheet,TEXT("key"))));
}
