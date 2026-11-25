
import pandas as pd
from sklearn.model_selection import train_test_split, cross_val_score, StratifiedKFold
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.neighbors import KNeighborsClassifier
from sklearn.metrics import classification_report, confusion_matrix, accuracy_score

# KNN eğitim verisini oku
df = pd.read_csv("dataset/DDA_KNN_training_data.csv")

print("İlk 5 kayıt:")
print(df.head())

print("\nSınıf dağılımı:")
print(df["target_class"].value_counts())

# Giriş özellikleri ve hedef sınıf
X = df[["deaths_per_min", "damage_events_per_min"]]
y = df["target_class"]

# Eğitim ve test verisi
X_train, X_test, y_train, y_test = train_test_split(
    X, y,
    test_size=0.2,
    random_state=42,
    stratify=y
)

# Ölçeklendirme ve KNN
model = Pipeline([
    ("scaler", StandardScaler()),
    ("knn", KNeighborsClassifier(n_neighbors=5))
])

# Modeli eğit
model.fit(X_train, y_train)

# Test sonuçları
y_pred = model.predict(X_test)

print("\nTest doğruluğu:")
print(accuracy_score(y_test, y_pred))

print("\nSınıflandırma raporu:")
print(classification_report(y_test, y_pred))

print("\nConfusion Matrix:")
print(confusion_matrix(y_test, y_pred))

# Çapraz doğrulama
cv = StratifiedKFold(n_splits=5, shuffle=True, random_state=42)
scores = cross_val_score(model, X, y, cv=cv, scoring="accuracy")

print("\n5-Fold Cross Validation:")
print("Fold sonuçları:", scores)
print("Ortalama doğruluk:", scores.mean())
for k in [3, 5, 7]:
    test_model = Pipeline([
        ("scaler", StandardScaler()),
        ("knn", KNeighborsClassifier(n_neighbors=k))
    ])

    scores = cross_val_score(
        test_model, X, y,
        cv=cv,
        scoring="accuracy"
    )

    print(f"K={k} | Ortalama doğruluk: {scores.mean():.4f}")
