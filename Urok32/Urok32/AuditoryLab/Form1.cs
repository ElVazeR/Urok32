using System.Data.SQLite;
using System.Data;
using System.Windows.Forms;
using System;
using System.IO;

namespace AuditoryLab
{
    public partial class Form1 : Form
    {
        private SQLiteConnection connection;

        public Form1()
        {
            InitializeComponent();
            comboBox1.Items.AddRange(new string[] {
                "Общая сумма продаж",
                "Общая сумма продаж по каждому магазину",
                "3 магазина с самым большим объёмом продаж",
                "3 магазина с минимальным объёмом продаж",
                "10 самых продаваемых товаров",
                "10 самых плохо продающихся товаров",
                "Рейтинг из 10 позиций самого ходового товара по каждому магазину",
                "Фамилия менеджера магазина, продавшего наибольшее по сумме количество акционных товаров",
                "Фамилия менеджера магазина, продавшего наибольшее количество акционных товаров"
            });

            connection = new SQLiteConnection("Data Source=SuperFour.db;Version=3;");
            connection.Open();
        }

        private void toolStripSplitButton1_ButtonClick(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "SQLite Database (*.db)|*.db";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                connection.Close();
                connection = new SQLiteConnection($"Data Source={openFileDialog.FileName};Version=3;");
                connection.Open();
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string[] queries = {
                // 1. Общая сумма продаж
                "SELECT SUM(Price * Quantity) AS 'Общая сумма продаж' FROM Sales",
                
                // 2. Общая сумма продаж по каждому магазину
                @"SELECT s.Name AS 'Магазин', SUM(sl.Price * sl.Quantity) AS 'Сумма продаж'
                  FROM Sales sl
                  JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                  JOIN Store s ON p.Store_FK = s.id
                  GROUP BY s.Name",
                  
                // 3. 3 магазина с самым большим объёмом продаж
                @"SELECT s.Name AS 'Магазин', SUM(sl.Price * sl.Quantity) AS 'Сумма продаж'
                  FROM Sales sl
                  JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                  JOIN Store s ON p.Store_FK = s.id
                  GROUP BY s.Name
                  ORDER BY SUM(sl.Price * sl.Quantity) DESC
                  LIMIT 3",
                  
                // 4. 3 магазина с минимальным объёмом продаж
                @"SELECT s.Name AS 'Магазин', SUM(sl.Price * sl.Quantity) AS 'Сумма продаж'
                  FROM Sales sl
                  JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                  JOIN Store s ON p.Store_FK = s.id
                  GROUP BY s.Name
                  ORDER BY SUM(sl.Price * sl.Quantity) ASC
                  LIMIT 3",
                  
                // 5. 10 самых продаваемых товаров
                @"SELECT ProductName AS 'Товар', SUM(Quantity) AS 'Количество продаж'
                  FROM Sales
                  GROUP BY ProductName
                  ORDER BY SUM(Quantity) DESC
                  LIMIT 10",
                  
                // 6. 10 самых плохо продающихся товаров
                @"SELECT ProductName AS 'Товар', SUM(Quantity) AS 'Количество продаж'
                  FROM Sales
                  GROUP BY ProductName
                  ORDER BY SUM(Quantity) ASC
                  LIMIT 10",
                  
                // 7. Рейтинг товаров по магазинам
                @"WITH RankedProducts AS (
                    SELECT 
                        s.Name AS 'Магазин',
                        sl.ProductName AS 'Товар',
                        SUM(sl.Quantity) AS 'Количество',
                        ROW_NUMBER() OVER (PARTITION BY s.id ORDER BY SUM(sl.Quantity) DESC) AS Rank
                    FROM Sales sl
                    JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                    JOIN Store s ON p.Store_FK = s.id
                    GROUP BY s.id, sl.ProductName
                  )
                  SELECT Магазин, Товар, Количество
                  FROM RankedProducts
                  WHERE Rank <= 10
                  ORDER BY Магазин, Rank",
                  
                // 8. Менеджер с наибольшей суммой акционных товаров
                @"SELECT p.Surname AS 'Менеджер', SUM(sl.Price * sl.Quantity) AS 'Сумма продаж'
                  FROM Sales sl
                  JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                  WHERE sl.Stock IS NOT NULL
                  GROUP BY p.Personal_ID
                  ORDER BY SUM(sl.Price * sl.Quantity) DESC
                  LIMIT 1",
                  
                // 9. Менеджер с наибольшим количеством акционных товаров
                @"SELECT p.Surname AS 'Менеджер', SUM(sl.Quantity) AS 'Количество'
                  FROM Sales sl
                  JOIN Personal p ON sl.Sales_FK = p.Personal_ID
                  WHERE sl.Stock IS NOT NULL
                  GROUP BY p.Personal_ID
                  ORDER BY SUM(sl.Quantity) DESC
                  LIMIT 1"
            };

            if (comboBox1.SelectedIndex >= 0)
            {
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(queries[comboBox1.SelectedIndex], connection);
                DataTable table = new DataTable();
                adapter.Fill(table);
                dataGridView1.DataSource = table;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "CSV файлы (*.csv)|*.csv";
            saveFileDialog.FileName = "Отчет.csv";

            if (saveFileDialog.ShowDialog() == DialogResult.OK && dataGridView1.DataSource != null)
            {
                DataTable table = (DataTable)dataGridView1.DataSource;
                string csvContent = "";

                foreach (DataColumn column in table.Columns)
                {
                    csvContent += column.ColumnName + ",";
                }
                csvContent = csvContent.TrimEnd(',') + "\n";

                // Добавляем данные
                foreach (DataRow row in table.Rows)
                {
                    foreach (object item in row.ItemArray)
                    {
                        csvContent += item.ToString() + ",";
                    }
                    csvContent = csvContent.TrimEnd(',') + "\n";
                }

                // Сохраняем файл
                File.WriteAllText(saveFileDialog.FileName, csvContent);
            }
        }
    }
}

