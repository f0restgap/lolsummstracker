import sys
from PySide6.QtWidgets import QApplication, QWidget
from PySide6.QtCore import Qt
from PySide6.QtGui import QScreen

class OverlayWindow(QWidget):
    def __init__(self):
        super().__init__()
        # Set window flags for always-on-top and frameless
        self.setWindowFlags(Qt.WindowStaysOnTopHint | Qt.FramelessWindowHint)
        self.setWindowTitle("LolSummsTracker")
        
        # Apply QSS styling
        self.setStyleSheet("""
            QWidget {
                background-color: rgba(30, 30, 30, 180);
                border: 1px solid #555;
                border-radius: 4px;
            }
        """)

        # Apply QSS styling
        self.setStyleSheet("""
            QWidget {
                background-color: rgba(30, 30, 30, 180);
                border: 1px solid #555;
                border-radius: 4px;
            }
        """)

        # Get primary screen geometry
        screen = QApplication.primaryScreen()
        if screen:
            geometry = screen.geometry()
            # Calculate fixed size: 1/8th width, 1/4th height
            width = int(geometry.width() / 8)
            height = int(geometry.height() / 4)
            self.resize(width, height)
            
            # Calculate fixed position: 20px from bottom, 20px from left
            x = geometry.x() + 20
            y = geometry.y() + (geometry.height() - height - 20)
            self.move(x, y)

    def show_info(self):
        print(f"Window size: {self.size().width()}x{self.size().height()}")
        print(f"Window position: {self.pos().x()}, {self.pos().y()}")

if __name__ == "__main__":
    app = QApplication(sys.argv)
    window = OverlayWindow()
    window.show()
    window.show_info()
    sys.exit(app.exec())
