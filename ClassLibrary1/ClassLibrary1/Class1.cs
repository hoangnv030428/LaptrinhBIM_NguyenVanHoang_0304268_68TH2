using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System.Windows.Forms;

namespace ClassLibrary1
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();
            Document doc = uidoc.Document;

            string modelPath = doc.PathName;
            if (string.IsNullOrEmpty(modelPath))
            {
                MessageBox.Show("Vui lòng lưu file Revit (.rvt) trước khi xuất dữ liệu!");
                return Result.Cancelled;
            }

            string filePath = Path.Combine(Path.GetDirectoryName(modelPath), "Result.txt");
            using (StreamWriter sw = new StreamWriter(filePath))
            {
                sw.WriteLine("ColumnType\tChieuDai(Height)\tChieuRong(b)\tChieuCaoTietDien(h)\tTheTich(Volume)");

                foreach (ElementId elemId in ids)
                {
                    Element elem = doc.GetElement(elemId);
                    FamilyInstance column = elem as FamilyInstance;

                    // Kiểm tra đối tượng là Cột kết cấu (OST_StructuralColumns) hoặc Cột kiến trúc (OST_Columns)
                    if (column != null && column.Category != null &&
                       (column.Category.Id.Value == (long)BuiltInCategory.OST_StructuralColumns ||
                        column.Category.Id.Value == (long)BuiltInCategory.OST_Columns))
                    {
                        string typeName = column.Name;
                        double length = findLength(column);         // Chiều cao/dài của cột
                        double width = findWidth(column, doc);      // Bề rộng tiết diện (b)
                        double depth = findDepth(column, doc);      // Chiều cao tiết diện (h)
                        double volume = findVolume(column);         // Thể tích cột

                        sw.WriteLine($"{typeName}\t{length:F3}\t{width:F3}\t{depth:F3}\t{volume:F3}");
                    }
                }
            }

            MessageBox.Show("Đã lưu file dữ liệu của cột thành công tại:\n" + filePath);
            return Result.Succeeded;
        }

        // 1. Lấy chiều dài (chiều cao đứng của cột) - Quy đổi từ feet sang mét (m)
        private double findLength(Element elem)
        {
            Parameter p = elem.get_Parameter(BuiltInParameter.INSTANCE_LENGTH_PARAM) ?? elem.LookupParameter("Length");
            if (p != null)
                return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), UnitTypeId.Meters);
            return 0.0;
        }

        // 2. Lấy chiều rộng tiết diện cột (b) nằm trong FamilySymbol (Type) - Quy đổi sang mét (m)
        private double findWidth(FamilyInstance column, Document doc)
        {
            ElementType symbol = doc.GetElement(column.GetTypeId()) as ElementType;
            if (symbol == null) return 0.0;

            Parameter p = symbol.LookupParameter("b")
                       ?? symbol.LookupParameter("Width")
                       ?? symbol.LookupParameter("Depth");
            if (p != null)
                return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), UnitTypeId.Meters);
            return 0.0;
        }

        // 3. Lấy chiều cao tiết diện cột (h) nằm trong FamilySymbol (Type) - Quy đổi sang mét (m)
        private double findDepth(FamilyInstance column, Document doc)
        {
            ElementType symbol = doc.GetElement(column.GetTypeId()) as ElementType;
            if (symbol == null) return 0.0;

            Parameter p = symbol.LookupParameter("h")
                       ?? symbol.LookupParameter("Height")
                       ?? symbol.LookupParameter("Depth");
            if (p != null)
                return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), UnitTypeId.Meters);
            return 0.0;
        }

        // 4. Lấy thể tích cột - Quy đổi từ feet khối sang mét khối (m3)
        private double findVolume(Element elem)
        {
            Parameter p = elem.get_Parameter(BuiltInParameter.HOST_VOLUME_COMPUTED) ?? elem.LookupParameter("Volume");
            if (p != null)
                return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), UnitTypeId.CubicMeters);
            return 0.0;
        }
    }
}