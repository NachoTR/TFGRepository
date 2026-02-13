
CREATE TABLE `user` (
  `id` CHAR(36) NOT NULL,
  
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `user_info` (
  `user_id` CHAR(36) NOT NULL,

  `preferred_language` ENUM('en','es') NOT NULL DEFAULT 'es',

  `annual_concert_attendance` ENUM('0','1-2','3-5','5+') NOT NULL,
  
  `listening_method` ENUM('headphones','external_speakers','other') DEFAULT NULL,

  PRIMARY KEY (`user_id`),

  CONSTRAINT `fk_user_id`
    FOREIGN KEY (`user_id`)
    REFERENCES `user` (`id`)
    ON DELETE CASCADE
    ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;


CREATE TABLE `musical_genre` (
  `id` INT NOT NULL AUTO_INCREMENT,
  
  `musical_genre_name` VARCHAR(50) NOT NULL,

  PRIMARY KEY (`id`),
  
  UNIQUE KEY `uq_musical_genre_name` (`musical_genre_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- =========================================
-- Junction table used to indicate which musical genres a user likes
-- =========================================
CREATE TABLE `user_info_musical_genre` (
  `user_id` CHAR(36) NOT NULL,
  
  `musical_genre_id` INT NOT NULL,

  PRIMARY KEY (`user_id`, `musical_genre_id`),

  CONSTRAINT `fk_user_info_user_id`
    FOREIGN KEY (`user_id`)
    REFERENCES `user_info` (`user_id`)
    ON DELETE CASCADE
    ON UPDATE CASCADE,

  CONSTRAINT `fk_musical_genre_id`
    FOREIGN KEY (`musical_genre_id`)
    REFERENCES `musical_genre` (`id`)
    ON DELETE CASCADE
    ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;



