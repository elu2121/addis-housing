export interface UserProfile {
  id: string;
  fullName: string;
  email: string | null;
  phone: string | null;
  isSeeker: boolean;
  isOwner: boolean;
  isAdmin: boolean;
  isChecker?: boolean;
  verificationStatus: string;
  preferredLanguage: 'en' | 'am';
  isActive: boolean;
  createdAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface RegisterRequest {
  fullName: string;
  email?: string;
  phone?: string;
  password: string;
  preferredLanguage: 'en' | 'am';
  isSeeker: boolean;
  isOwner: boolean;
}

export interface LoginRequest {
  identifier: string;
  password: string;
}

export interface UpdateProfileRequest {
  fullName: string;
  preferredLanguage: 'en' | 'am';
  isSeeker: boolean;
  isOwner: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}
