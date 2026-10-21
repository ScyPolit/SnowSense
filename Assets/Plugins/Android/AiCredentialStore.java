package com.snowsense.ai;

import android.content.Context;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.security.KeyStore;
import java.util.Arrays;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** Device-local provider configuration. No provider secret is compiled into the APK. */
public final class AiCredentialStore {
    private static final String ALIAS="SnowSense.AI.v1";
    private static final byte[] MAGIC=new byte[]{83,78,65,73,1};
    private static SecretKey key() throws Exception {
        KeyStore store=KeyStore.getInstance("AndroidKeyStore");store.load(null);
        if(!store.containsAlias(ALIAS)) {
            KeyGenerator generator=KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES,"AndroidKeyStore");
            generator.init(new KeyGenParameterSpec.Builder(ALIAS,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).setKeySize(256).build());
            generator.generateKey();
        }
        return (SecretKey)store.getKey(ALIAS,null);
    }
    public static void save(Context context,String json) {
        try {
            if(json==null || json.length()>16384) throw new IllegalArgumentException();
            Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");cipher.init(Cipher.ENCRYPT_MODE,key());
            ByteArrayOutputStream out=new ByteArrayOutputStream();out.write(MAGIC);out.write(cipher.getIV().length);out.write(cipher.getIV());
            out.write(cipher.doFinal(json.getBytes(StandardCharsets.UTF_8)));
            File temporary=new File(context.getFilesDir(),"ai-credentials.pending");
            Files.write(temporary.toPath(),out.toByteArray());
            Files.move(temporary.toPath(),new File(context.getFilesDir(),"ai-credentials.bin").toPath(),java.nio.file.StandardCopyOption.REPLACE_EXISTING);
        } catch(Exception error) { throw new IllegalStateException("AI private configuration could not be saved"); }
    }
    public static String load(Context context) {
        File file=new File(context.getFilesDir(),"ai-credentials.bin");
        if(!file.exists()) return "";
        try {
            byte[] input=Files.readAllBytes(file.toPath());
            if(input.length<34 || input.length>32768 || !Arrays.equals(MAGIC,Arrays.copyOf(input,5))) throw new IllegalArgumentException();
            int length=input[5]&255;
            if(length<12 || length>16 || input.length<=6+length+16) throw new IllegalArgumentException();
            Cipher cipher=Cipher.getInstance("AES/GCM/NoPadding");
            cipher.init(Cipher.DECRYPT_MODE,key(),new GCMParameterSpec(128,Arrays.copyOfRange(input,6,6+length)));
            return new String(cipher.doFinal(Arrays.copyOfRange(input,6+length,input.length)),StandardCharsets.UTF_8);
        } catch(Exception error) { throw new IllegalStateException("AI private configuration could not be read"); }
    }
}
