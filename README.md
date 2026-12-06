# StereoImageLayers.Cs

●本ソフトについて  
・複数の立体視用画像(左右２枚)、もしくは１枚の画像を左右に読み込みレイヤーで管理し合成出力するツールです。  
・アルファ値(透過情報)を持つ画像の入力と出力に対応しています。  
・画像をレイヤーで読み込むため、画像同士の奥行き調整(前後の入れ替え)ができます。  
・レイヤー毎に左右の視差ズレを調整できます。奥行と視差設定を行い自然な立体画像に調整できます。  

●実行方法・環境について  
・JavaからC#に移行しました。Windowsでのみ実行可能です。  

・GUI起動後、立体視用の２つの画像を選択しレイヤー枠にD＆Dで読み込みます。  
・画像１枚の読み込みも可能で、左右２枚に展開するか片方に展開するか選択します。  
・２つの画像の解像度が異なる場合、画像を読み込むことができません。  
・出力した画像は別ツール「StereoImageCropper.Cs」で整えて下さい。  

・Windowsにて開発・テストしています。  
・.NET SDK:Version:10.0.404  

.NET / Windows Presentation Foundation (WPF)  
Copyright (c) .NET Foundation and Contributors  
License: MIT License  
https://github.com/dotnet/runtime  
https://github.com/dotnet/wpf  

●免責事項  
・作成者または著作権保持者は、本ソフトウエアの利用によって生じた損害の一切の責任を負わないものとします。  
・フリーソフトとして公開するため、MIT License　を適用します。  

.


