export type User = {
  id: number;
  name: string;
  email: string;
  avatar?: string;
};

export type Auth = {
  user: User | null;
};

export type Passkey = {
  id: number;
  name: string;
  createdAt: string;
  lastUsedAt: string | null;
};

export type TwoFactorSetupData = {
  svg: string;
  url: string;
};

export type TwoFactorSecretKey = {
  secretKey: string;
};
