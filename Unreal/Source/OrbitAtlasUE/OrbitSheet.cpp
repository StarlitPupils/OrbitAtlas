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
}
bool SOrbitDesk::IsBorderless()const{
    if(GEngine&&GEngine->GameViewport){
        if(auto window=GEngine->GameViewport->GetWindow())return window->GetWindowMode()!=EWindowMode::Windowed;
    }
    return false;
}
void SOrbitDesk::ToggleBorderless(){
    if(!GEngine||!GEngine->GameViewport)return;
    auto* settings=GEngine->GetGameUserSettings();
    auto window=GEngine->GameViewport->GetWindow();
    if(!settings||!window)return;
    if(IsBorderless()){
        if(RestoredSize.X<800)RestoredSize=FIntPoint(1280,720);
        ChangeResolution(RestoredSize.X,RestoredSize.Y);
        return;
    }
    const auto size=window->GetClientSizeInScreen();
    RestoredSize=FIntPoint(FMath::RoundToInt(size.X),FMath::RoundToInt(size.Y));
    settings->SetFullscreenMode(EWindowMode::WindowedFullscreen);
    settings->SetScreenResolution(settings->GetDesktopResolution());
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
}
void SOrbitDesk::ChangeResolution(int width,int height){
    if(!GEngine)return;
    auto* settings=GEngine->GetGameUserSettings();
    if(!settings||width<800||height<500)return;
    if(auto* viewport=GEngine->GameViewport.Get()){
        if(auto window=viewport->GetWindow()){
            if(window->IsWindowMaximized())window->Restore();
        }
    }
    settings->SetFullscreenMode(EWindowMode::Windowed);
    settings->SetScreenResolution(FIntPoint(width,height));
    settings->ApplyResolutionSettings(false);
    settings->ConfirmVideoMode();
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
    ReadChart();
    Paper->SetHeightOverride(Graph?108:681);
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
        auto bar=SNew(SHorizontalBox);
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
            if(width>0)bar->AddSlot().AutoWidth().VAlign(VAlign_Center).Padding(j?10:0,0,0,0)
                [SNew(SBox).WidthOverride(width)[child.ToSharedRef()]];
            else if(id)bar->AddSlot().AutoWidth().VAlign(VAlign_Center).Padding(j?10:0,0,0,0)[child.ToSharedRef()];
            else bar->AddSlot().FillWidth(1).VAlign(VAlign_Center).Padding(j?12:0,0,0,0)[child.ToSharedRef()];
        }
        if(tone)Rows->AddSlot().Padding(0,0,4,9)[SNew(SBorder).BorderImage(tone==2?&header:&tile).Padding(FMargin(18,13))[bar]];
        else Rows->AddSlot().Padding(1,2,4,Graph?7:11)[bar];
    }
    Rows->SetScrollOffset(Num(Sheet,TEXT("reset"))?0:Offsets.FindRef(Str(Sheet,TEXT("key"))));
}
