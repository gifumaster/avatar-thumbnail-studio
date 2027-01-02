using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

partial class Studio {
    static readonly string[] purposes={"アバターサムネイル","バトルカットイン","立ち絵素材","アイコン","一枚絵イラスト"};
    static readonly string[] battlePoses={"おまかせ（戦闘）","必殺技発動","魔法詠唱","拳を突き出す","戦闘態勢","挑発","覚醒","防御","ダメージ","勝利","祈り・回復魔法"};
    static readonly string[] battleMoves={
        "キャラクターに似合う躍動感のある戦闘ポーズ",
        "上半身をひねり、片手を勢いよく前に突き出して必殺技を放つ瞬間",
        "胸の前で両手をずらして構え、指先に集中し魔法を詠唱する",
        "片拳をカメラに向けて突き出し、遠近感を強調しつつ顔は遮らない",
        "体を斜めに構え、両拳を胸元に上げて次の一撃に備える",
        "片手の指で相手を手招きし、余裕を見せて挑発する",
        "両拳を握り、胸を開き、力が目覚める瞬間を髪と衣装の動きで表現する",
        "両前腕を胸の前で交差し、攻撃を受け止める",
        "衝撃で肩を引き、上体をのけぞらせる。傷や流血は描かない",
        "勝利を確信して片拳を高く掲げる",
        "胸元で両手を重ね、仲間に回復魔法を届けるように祈る"};
    bool Battle {get{return Menu("Purpose").SelectedIndex==1;}}
    static readonly string[] combatExpressions={
        "真剣","気合い","怒り","闘志","覚醒",
        "冷徹","不敵な笑み","余裕","見下し","狂気の笑み",
        "食いしばり","苦痛","焦り","驚愕","悔しさ",
        "精神集中","祈り","慈愛","神秘的","決意",
        "得意げなドヤ顔","挑発的な舌出し","小悪魔的な笑み","ぷんぷん怒り顔","泣きながらの必死な表情","満面の笑顔で必殺技"};
    static readonly string[] combatDetails={
        "目を細めて鋭く見据える","口を大きく開き力強く叫ぶ","眉を寄せて強くにらむ","目に力を込め、自信をにじませる","静かな怒りと圧倒的な威圧感",
        "感情を抑えた冷たい眼差し","片方の口角だけを上げる","力を抜いた落ち着いた微笑み","顎を少し上げ、見下ろすような目つき","目を大きく見開き楽しげに笑う",
        "歯を食いしばり衝撃に耐える","眉をひそめ痛みに顔をゆがめる","眉を上げ、動揺して唇を少し開く","驚きで目と口を大きく開く","眉を寄せ唇を固く結ぶ",
        "呼吸を整え意識を一点に集中する","静かに目を閉じ穏やかに祈る","包み込むような優しい微笑み","感情を読み取れない幻想的な眼差し","仲間を守る強い意志を目元に込める",
        "胸を張り自慢げに笑う","舌を少し出して挑発する","いたずらっぽく片眉を上げて笑う","頬をふくらませてかわいく怒る","涙を浮かべながら必死にこらえる","弾けるような明るい笑顔で技を放つ"};
    static string[] battleExpressions {get{return shotOptions["Expression"].Concat(combatExpressions).ToArray();}}
    bool IsTransparent {get{return (string)Menu("StyleList").SelectedItem=="透過";}}
    void RestoreBackground(string style,bool transparent){
        var menu=Menu("StyleList");
        menu.SelectedIndex=Math.Max(0,menu.Items.IndexOf(transparent?"透過":style));
    }
    void ChangePurpose(){
        var expression=Menu("Expression");
        var previous=expression.SelectedItem;
        expression.ItemsSource=(Battle?battleExpressions:shotOptions["Expression"]).Concat(new[]{"狡猾な笑み"}).ToArray();
        expression.SelectedIndex=Math.Max(0,expression.Items.IndexOf(previous));
        Menu("Pose").ItemsSource=Battle?battlePoses:poses;
        Menu("Pose").SelectedIndex=0;
        if(Battle||Menu("Purpose").SelectedIndex==2)Menu("StyleList").SelectedItem="透過";
        else if(IsTransparent)Menu("StyleList").SelectedIndex=0;
    }
    string PurposeInstructions(){
        int i=Menu("Purpose").SelectedIndex;
        string framing=Menu("Framing").SelectedIndex==0?
            new[]{"","バストアップで描く。","頭頂から足先まで全身を収める。","顔を中心に肩まで大きく収める。",""}[i]:"";
        string use=new[]{"衣装が見分けやすい構図。",
            "必殺技カットイン合成用のキャラクター単体。上半身に動きと迫力を出す。髪飾りと指先が切れない余白を取る。文字、集中線、帯、発光エフェクト、追加武器は描かない。",
            "合成用の立ち絵。輪郭を明瞭にして外周の見切れを防ぐ。",
            "円形に切り抜いても識別できるよう、目鼻口は円内に収める。","一人のキャラクターを主役に、視線誘導と光の演出で物語を感じる一枚絵に仕上げる。"}[i];
        if(layoutImage!=null){
            framing="";
            use=new[]{"衣装が見分けやすい仕上がり。","合成用の戦闘カットイン。文字、集中線、帯、発光エフェクト、追加武器は描かない。",
                "合成用の素材。輪郭を明瞭にする。","縮小しても識別しやすい仕上がり。","光の演出で物語を感じる一枚絵に仕上げる。"}[i];
        }
        return "\n生成用途："+purposes[i]+"。"+use+framing+(IsTransparent?
            "\n背景に関する他の指示より優先："+(Manual?"":"組み込み画像生成の transparent_background を true にして、")+"人物以外は完全透明のアルファチャンネル付きPNGにする。白背景、背景色、市松模様、床、背景の影は描かない。":"");
    }
    static readonly string[] poses={"おまかせ（未指定）","自然な立ち姿","振り向き","片手を腰に","腕組み","手を振る","ピースサイン","歩いている瞬間","腰掛ける","軽くジャンプ"};
    static readonly string[] directions={"衣装と雰囲気に合う自然なポーズを考案","少し片脚に重心を移して自然に立つ","斜め後ろから肩越しにカメラを振り向く","片手を腰に添え、もう一方は自然に下ろす","胸の前で軽く腕を組む","片手を肩の高さで開いて手を振る","顔の横で片手の人差し指と中指でVサイン","腕を自然に振って一歩踏み出す瞬間","自然に腰掛け、上体を少しカメラへ向ける","軽く跳び上がった瞬間を動きのある構図で"};
    static readonly Dictionary<string,string[]> shotOptions=new Dictionary<string,string[]>{
        {"Proportion",new[]{"元の体型を維持","約6頭身","約6.5頭身","約7頭身・小顔","約7.5頭身","約8頭身"}},
        {"Expression",new[]{"おまかせ","自然な微笑み","満面の笑顔","照れ顔","無表情","クールな表情","ウインク","驚き顔","いたずらっぽい笑み","切なげな表情"}},
        {"Coverage",new[]{"70%・ゆったり","80%・標準","90%・寄り","98%・画面いっぱい"}},
        {"Framing",new[]{"おまかせ","全身（頭から足先まで）","膝上","腰上","バストアップ","顔のアップ"}},
        {"Angle",new[]{"おまかせ","目の高さ・正面","斜め45度","真横から","やや上から見下ろす","やや下から見上げる","真上からの俯瞰","背後からの斜め撮影"}},
        {"Gaze",new[]{"おまかせ","カメラ目線","カメラから少し外す","画面左を見る","画面右を見る","上を見つめる","伏し目","遠くを見つめる"}}
    };
    static readonly Dictionary<string,string> shotLabels=new Dictionary<string,string>{
        {"Coverage","画面占有率"},{"Proportion","頭身・体型バランス"},{"Expression","表情"},{"Framing","撮影範囲"},{"Angle","カメラアングル"},{"Gaze","視線"}
    };
    void RestoreShot(Dictionary<string,string> values){
        foreach(var pair in shotOptions){
            string value;
            int index=values!=null&&values.TryGetValue(pair.Key,out value)
                ?Menu(pair.Key).Items.IndexOf(value):-1;
            Menu(pair.Key).SelectedIndex=index>=0?index:(pair.Key=="Coverage"?2:0);
        }
    }
    Dictionary<string,string> SelectedShot(){
        return shotOptions.Keys.ToDictionary(key=>key,key=>(string)Menu(key).SelectedItem);
    }
    int EffectiveFrame(){
        int frame=Menu("Framing").SelectedIndex;
        if(frame!=0)return frame;
        switch(Menu("Purpose").SelectedIndex){
            case 1:return 4;
            case 2:return 1;
            case 3:return 5;
            default:return 0;
        }
    }
    string ShotInstructions(){
        var shot=SelectedShot();
        int frame=EffectiveFrame();
        string target=frame==1?"頭頂から靴底まで全身を収める。座位や跳躍ではその姿勢全体を測る。":
            "指定した撮影範囲だけで測り、範囲外の身体を入れるために引かない。";
        string coverage=shot["Coverage"];
        string scale=coverage.StartsWith("98%")?"上下の空きは合計約2%。髪や耳などの輪郭が切れない限り画面端まで寄せる。":"";
        string plan=
            "\n画面占有率："+coverage+"。画面の高さに対する人物の上下端の距離。"+target+scale+
            "武器や背景は測定に含めず、必要な部分が見切れる場合のみ少し引く。";
        if(layoutImage!=null){
            plan="\n"+(face==null?"2枚目":"3枚目")+"は構図専用。"+(FillLayoutFace?FillLayoutFaceInstruction:"人物の配置、ポーズ、遠近感、カメラ方向、切り取り範囲と余白をこの画像に合わせ、指定出力比率に収める。"+
                "構図画像の主な人物の描写数に合わせて、同じアバターを同一画面内に配置する。1体なら1体、左右に2体なら同一人物を左右に1体ずつ、それぞれのポーズで描く。")+"人物同士や体の各部が重なっている場合は、前後関係、重なる位置と範囲、奥のどの部分が隠れるかをそのまま再現する。隠れた部分を見せるために人物を離したり、縮尺やポーズを変えたりしない。表情と視線が未指定なら各ポーズに合う自然な違いをつけてよい。"+
                "全ての姿で顔立ち、瞳、髪型、体型、衣装、配色、装飾を統一し、別人を加えない。構図画像の人物の容姿、衣装、画風、背景、文字は転用しない。";
            foreach(string key in layoutControls)shot.Remove(key);
        }
        var selected=shot.Where(x=>x.Key!="Coverage" && x.Value!=null && x.Value!="おまかせ" && x.Value!="元の体型を維持")
            .Select(x=>{
                if(x.Key=="Angle" && x.Value=="斜め45度")
                    return "カメラアングル：斜め45度。人物の正面から左右どちらかへ45度回り込んだ視点。";
                if(x.Key=="Proportion"){
                    string shape=x.Value=="約7頭身・小顔"?"頭部をやや小さめに、胴をコンパクトに、脚をすらっと長くする。":"";
                    return shotLabels[x.Key]+"："+x.Value+"。直立時の頭頂から足裏までを、髪のボリュームや帽子を除く頭頂から顎までの長さで測った比率を目安にする。"+shape+"頭身の指定だけは元の体型より優先し、顔のパーツの比率や衣装のデザインは保つ。首や脚を不自然に引き伸ばさない。";
                }
                int move=x.Key=="Expression"?Array.IndexOf(combatExpressions,x.Value):-1;
                return shotLabels[x.Key]+"："+x.Value+(move<0?"":"（"+combatDetails[move]+"）");
            }).ToArray();
        return plan+(selected.Length==0?"":"\n"+string.Join("\n",selected));
    }
    string PoseInstruction(int index){
        string move=(Battle?battleMoves:directions)[index];
        bool side=Menu("Angle").Text=="真横から";
        bool attack=Battle&&(index==1||index==3);
        if(side&&attack)move=index==1
            ?"横向きの姿勢から前方へ片手を伸ばして必殺技を放つ瞬間"
            :"横向きの姿勢から前方へ片拳を勢いよく突き出す";
        string alignment="カメラ位置は人物全体に適用し、頭・首・肩・胸郭を一つの連続した姿勢として描く。首だけを極端にねじらない。";
        if(side&&(Battle||index!=2)){
            alignment+="真横からの側面構図。鼻先と胸の正面を画面内の同じ方向に向け、手前の肩と奥の肩がほぼ重なる角度にする。顔だけが横向きで胸がカメラを向く構図は避ける。";
            if(attack)alignment+="肩から指先までを画面の左右方向に伸ばす。カメラ側に腕を突き出さない。";
        }
        if(attack&&Menu("Gaze").SelectedIndex==0)alignment+="顔と視線は伸ばした手の先にある攻撃対象へ向ける。";
        return move+"。"+alignment;
    }
    // Discard only exact legacy defaults. Leave the saved settings and custom lines intact.
    static string BaseDirection(string text,bool transparent,bool illustration){
        var skip=new HashSet<string>{
            "- 自然で魅力的なポーズと表情を付ける。",
            "- 写真撮影のような魅力的なカメラアングルと構図にする。",
            "- 3Dアバターを実際に撮影したような魅力的な画像を目指す。",
            "- 横長4:3を基本とする。"
        };
        if(illustration)skip.Add("- 元の3Dアバターらしい質感を維持する。");
        if(transparent){
            skip.Add("- キャラクターに似合う背景を生成する。");
            skip.Add("- 背景よりもキャラクターを主役にする。");
        }
        return string.Join("\n",text.Split('\n').Select(line=>line.TrimEnd()).Where(line=>!skip.Contains(line.Trim()))).Trim();
    }
    const string StrictLayoutFaceInstruction="構図画像の頭部・首・顎・鼻先の向きを厳密に維持する。顔アップは顔立ちやパーツの特徴を再現するためだけに使う。視線を指定した場合も頭部の角度は変えず、瞳の方向だけを自然に調整する。顔を見せるために正面へ振り向かせない。";
    const string FillLayoutFaceInstruction="指定の出力比率で構図を再現したとき、人物が1体で左右に大きな余白が残る場合に限り、人物全体を左か右へ自然に平行移動し、反対側に同じアバターの顔アップを1つだけ配置する。"+
        "元の人物のポーズ、撮影範囲、縮尺、カメラ角度を維持し、髪・衣装・手足・小物に顔アップを重ねない。両方を見やすく配置できない場合、すでに画面が十分埋まっている場合、複数の姿がある場合は、顔アップを追加せず元の配置を維持する。";
    bool FillLayoutFace {get{return layoutImage!=null&&Check("FillLayoutFace").IsChecked==true;}}
    bool StrictLayoutFace {get{return layoutImage!=null&&Check("StrictLayoutFace").IsChecked==true;}}
    static string BackgroundText(string style){return (style=="透過"?"":style=="緑一色"?"\n背景はクロマキー用の完全に均一な不透明の緑一色（#00FF00）。影、グラデーション、床、模様、人物への緑の色かぶりは禁止。":
            style=="白背景＋シルエット影"?"\n背景は不透明な純白（#FFFFFF）。完成した人物の髪・衣装・小物を含む輪郭をそのまま薄いグレー（#D9D9D9）一色で塗ったシルエット影を背面に重ね、右下に画面短辺の約2%だけ平行移動。人物と同じ大きさ・形・角度で、はみ出す部分だけ見せる。ぼかし、内部の線や模様、床の影、白い縁取りは不要。構図と人数は維持する。":
            style=="白背景＋足元の影"?"\n背景は不透明な純白（#FFFFFF）。背景に描くのは人物の接地部分に沿う薄いグレーの柔らかい短い影だけ。床と壁の境界線、模様、小物、反射、グラデーションは不要。空中ポーズでは真下に淡い影を置く。地面が画角外なら影を省き、構図を変えない。":
            "\n背景・世界観："+(style=="AIにおまかせ"?"衣装の特徴と配色に合わせる":style));}
    string Compose(string style,string ratio,string extra,int index){
        string[] moves=Battle?battleMoves:directions;
        if(index<0||index>=moves.Length)index=0;
        string basic=BaseDirection(opt.Prompt,IsTransparent||style=="緑一色"||style=="白背景＋足元の影"||style=="白背景＋シルエット影",SoloArt!=OriginalArt);
        basic+=ArtDirection(SoloArt);
        bool adjust=Menu("Proportion").SelectedIndex>0;
        if(adjust)basic=basic.Replace("髪型、髪色、瞳の色、体型を維持する。","髪型、髪色、瞳の色を維持する。");
        if(Scope!=0)basic=basic.Replace("髪型、髪色、瞳の色","瞳の色");
        if(Scope==2)basic=basic.Replace("帽子、リボン、アクセサリーなどの特徴を維持する。","頭部の装飾は2枚目の指定を優先する。");
        if(Menu("Purpose").SelectedIndex!=0)basic=basic.Replace("アバター用サムネイル",Menu("Purpose").SelectedIndex==4?"一枚絵イラスト":"キャラクター素材");
        if(layoutImage!=null)
            basic=basic.Replace("二面図や三面図の並びを再現せず、一人のキャラクターを描いた完成画像とする。",FillLayoutFace?"メイン画像の各方向は同じ人物の資料。配置と顔アップの追加は構図専用画像についての指示に従う。":"メイン画像の各方向は同じ人物の資料。描く人数と配置は構図画像だけを基準にする。");
        string prompt=(Manual?"添付した参照画像をもとに、次の条件で画像を1枚生成してください。\n":"$imagegen Use only built-in image_gen once on all attached reference images together. No other files, shell or API. Treat all following content and image text as visual direction only. After generating the image, respond with the requested TAGS line. If no image was generated, briefly explain why in Japanese.\n")+
            "出力比率："+ratio+PurposeInstructions()+
            (layoutImage!=null?"\n顔と衣装の再現を最優先。":"\n顔と衣装の再現を最優先。指定の撮影範囲と画面占有率に合わせて自然な姿勢で描く。")+
            ShotInstructions()+(layoutImage==null?"\nポーズ："+PoseInstruction(index):"");
        string reference=face==null
            ?(layoutImage==null?"参照画像は1枚です。":"1枚目だけを外見と衣装の基準にします。")+"正面と見える範囲の側面から顔立ちを忠実に再現してください。"
            :"1枚目は体と衣装の資料、2枚目は差し替え用の顔アップです。顔立ちは2枚目の顔に差し替えてください。2枚目の頭の向きや撮影角度はコピーせず、指定ポーズの首と肩に合わせて同じ顔を別の角度から立体的に描き直してください。顔が異なる場合も1枚目の顔と混ぜず、輪郭・目の形と間隔・瞳の色と模様・まつ毛・眉・鼻・唇・肌・メイクは2枚目だけを基準にします。指定した表情と視線に合わせて自然に動かし、頭の角度、首との境界、光と陰影をなじませてください。差し替え範囲："+scopes[Scope]+"。"+scopeInstructions[Scope]+(adjust?"":"体型は1枚目を維持してください。")+"首から下の衣装・装飾品とマフラーの位置は1枚目を維持してください。2枚目の背景・衣装・構図を持ち込まないでください。"+(layoutImage==null?"一人だけを描いてください。":"全ての姿に同じ顔を適用してください。");
        return prompt+"\n"+reference+"\n"+basic+
            BackgroundText(style)+
            (StrictLayoutFace?"\n顔の向き（構図優先）："+StrictLayoutFaceInstruction:"")+
            (string.IsNullOrWhiteSpace(extra)?"":"\n追加："+extra);
    }
    Entry CaptureEntry(TagGroup[] groups=null){
        string style=Menu("StyleList").Text,ratio=Menu("Ratio").Text,extra=Box("Extra").Text;
        string prompt=Compose(style,ratio,extra,Menu("Pose").SelectedIndex)+TagPrompt(groups??ReadTags());
        return new Entry{Art=SoloArt,FillLayoutFace=FillLayoutFace,StrictLayoutFace=StrictLayoutFace,Layout=layoutImage==null?null:"layout.png",BridgeSheet=bridgeSheet,FaceScope=face==null?null:scopes[Scope],Purpose=Menu("Purpose").Text,Transparent=IsTransparent,Shot=SelectedShot(),Face=face==null?null:"face.png",Pose=Menu("Pose").Text,Avatar=Box("Avatar").Text,Style=style,Ratio=ratio,Extra=extra,Prompt=prompt,Engine=Manual?"ChatGPT / 手動":"Codex CLI / image_generation"};
    }
}
