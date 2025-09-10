import requests


image_path = "C:/Users/diaze/OneDrive/Desktop/Prueba.png"


with open(image_path, "rb") as f:
    r = requests.post("http://127.0.0.1:5000/ocr", files={"image": f})

print("Respuesta del servidor:", r.text)

