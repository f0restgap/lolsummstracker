import sys
from PySide6.QtWidgets import QApplication, QWidget, QGridLayout, QLabel
from PySide6.QtCore import Qt
from PySide6.QtGui import QScreen, QPixmap

class OverlayWindow(QWidget):
    ROLE_SPELLS = {
        "TOP": "TP",
        "JUNGLE": "Smite",
        "MID": "Ignite",
        "ADC": "Barrier",
        "SUPPORT": "Heal"
    }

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
            QLabel {
                color: white;
                font-weight: bold;
            }
        """)

        # Get primary screen geometry
        screen = QApplication.primaryScreen()
        if screen:
            geometry = screen.geometry()
            # Calculate fixed height: 1/4th screen height
            height = int(geometry.height() / 4)
            self.setFixedHeight(height)

            # Calculate fixed position: 20px from bottom, 20px from left
            x = geometry.x() + 20
            y = geometry.y() + (geometry.height() - height - 20)

            self.move(x, y)

        # Initialize the grid layout
        self.grid_layout = QGridLayout(self)
        self.grid_layout.setSpacing(10)

        # Populate the grid
        self._setup_grid()

    def _setup_grid(self):
        # Row indices: 0 to 4 (TOP, JUNGLE, MID, ADC, SUPPORT)
        roles = ["TOP", "JUNGLE", "MID", "ADC", "SUPPORT"]

        # Calculate a dynamic icon size based on the window height.
        # We have 5 rows and want to account for margins and spacing.
        # Buffer: 20px top/bottom + (4 gaps * 10px spacing) = 80px
        max_icon_size = max(32, (self.height() - 80) // 5)

        #self.grid_layout.setColumnStretch(0, 5);
        for i, role in enumerate(roles):
            # Column 1: Role
            role_lower = role.lower()
            role_icon = self.load_icon(f"position_{role_lower}", max_icon_size)
            role_label = QLabel()
            role_label.setPixmap(role_icon)
            self.grid_layout.addWidget(role_label, i, 0)

            # Column 2: Spell 1 (Flash)
            flash_icon = self.load_icon("flash", max_icon_size)
            flash_label = QLabel()
            flash_label.setPixmap(flash_icon)
            self.grid_layout.addWidget(flash_label, i, 1)

            # Column 3: Spell 2 (Role specific)
            spell2_name = self.ROLE_SPELLS.get(role)
            spell2_icon = self.load_icon(spell2_name, max_icon_size)
            spell2_label = QLabel()
            spell2_label.setPixmap(spell2_icon)
            self.grid_layout.addWidget(spell2_label, i, 2)

    def load_icon(self, icon_name, size=48):
        path = f"assets/{icon_name}.png"
        pixmap = QPixmap(path)
        if not pixmap.isNull():
            # Scale the pixmap to the target size while maintaining aspect ratio
            return pixmap.scaled(size, size, Qt.KeepAspectRatio, Qt.SmoothTransformation)
        # Fallback: return a placeholder or handle missing icon
        return None

    def show_info(self):
        print(f"Window size: {self.size().width()}x{self.size().height()}")
        print(f"Window position: {self.pos().x()}, {self.pos().y()}")

if __name__ == "__main__":
    app = QApplication(sys.argv)
    window = OverlayWindow()
    window.show()
    window.show_info()
    sys.exit(app.exec())
