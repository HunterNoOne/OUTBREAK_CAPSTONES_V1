import { initializeApp } from "firebase/app";
import { getAuth, GoogleAuthProvider, signInWithPopup } from "firebase/auth";

// Dựa theo Project ID outbreak-e4215 của bạn
const firebaseConfig = {
  apiKey: "AIzaSyCdOQSk1UxFPvoi_IV92Rj6984HUvWthRA", 
  authDomain: "outbreak-e4215.firebaseapp.com",
  projectId: "outbreak-e4215",
  storageBucket: "outbreak-e4215.firebasestorage.app",
  messagingSenderId: "1234567890", // Tạm thời
  appId: "1:1234567890:web:123456" // Tạm thời
};

const app = initializeApp(firebaseConfig);
export const auth = getAuth(app);
export const googleProvider = new GoogleAuthProvider();

export const loginWithGooglePopup = async () => {
  const result = await signInWithPopup(auth, googleProvider);
  // Truyền true vào getIdToken để ÉP Firebase tạo Token MỚI NHẤT
  // (đảm bảo luôn có Custom Claim Role từ Backend nếu vừa được cấp)
  const idToken = await result.user.getIdToken(true);
  return idToken;
};
