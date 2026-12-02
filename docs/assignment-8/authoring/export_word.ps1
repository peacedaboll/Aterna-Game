$wordApp=New-Object -ComObject Word.Application
$wordApp.Visible=$false
$wordApp.DisplayAlerts=0
try {
 $reportDoc=$wordApp.Documents.Open('C:\Users\genst\Documents\Aterna_Задание_8\Aterna_Итоговый_отчёт_Задание_8.docx')
 foreach($styleId in @(-20,-21)){
  $tocStyle=$reportDoc.Styles.Item($styleId)
  $tocStyle.Font.Size=12
  $tocStyle.ParagraphFormat.LineSpacingRule=0
  $tocStyle.ParagraphFormat.SpaceBefore=0
  $tocStyle.ParagraphFormat.SpaceAfter=3
 }
 $reportDoc.Fields.Update() | Out-Null
 foreach($tocItem in $reportDoc.TablesOfContents){$tocItem.Update()}
 $reportDoc.Repaginate()
 foreach($tocItem in $reportDoc.TablesOfContents){$tocItem.UpdatePageNumbers()}
 $reportDoc.Save()
 $reportDoc.ExportAsFixedFormat('C:\Users\genst\Documents\Aterna_Задание_8\Aterna_Итоговый_отчёт_Задание_8.pdf',17)
 'Pages: '+$reportDoc.ComputeStatistics(2)
 $reportDoc.Close(0)
} finally { $wordApp.Quit(); [System.Runtime.InteropServices.Marshal]::ReleaseComObject($wordApp) | Out-Null }
