CREATE DATABASE IF NOT EXISTS papelaria_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;
USE papelaria_db;

CREATE TABLE IF NOT EXISTS usuarios (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome_completo VARCHAR(120) NOT NULL,
  usuario VARCHAR(50) NOT NULL,
  senha_hash VARCHAR(255) NOT NULL,
  perfil ENUM('ADMIN', 'VENDEDOR') NOT NULL DEFAULT 'VENDEDOR',
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_usuarios_usuario (usuario)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS clientes (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome VARCHAR(120) NOT NULL,
  documento VARCHAR(20) NULL,
  email VARCHAR(120) NULL,
  telefone VARCHAR(30) NULL,
  endereco VARCHAR(255) NULL,
  criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_clientes_documento (documento),
  KEY idx_clientes_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS categorias (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome VARCHAR(80) NOT NULL,
  descricao VARCHAR(255) NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_categorias_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS fornecedores (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome VARCHAR(120) NOT NULL,
  documento VARCHAR(20) NULL,
  email VARCHAR(120) NULL,
  telefone VARCHAR(30) NULL,
  criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_fornecedores_documento (documento),
  KEY idx_fornecedores_nome (nome)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS produtos (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  categoria_id INT UNSIGNED NOT NULL,
  sku VARCHAR(40) NOT NULL,
  nome VARCHAR(140) NOT NULL,
  descricao VARCHAR(255) NULL,
  preco_venda DECIMAL(12,2) NOT NULL,
  custo DECIMAL(12,2) NOT NULL DEFAULT 0,
  estoque_minimo INT UNSIGNED NOT NULL DEFAULT 5,
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_produtos_sku (sku),
  KEY idx_produtos_nome (nome),
  KEY idx_produtos_categoria (categoria_id),
  CONSTRAINT fk_produtos_categoria FOREIGN KEY (categoria_id)
    REFERENCES categorias (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_produtos_preco CHECK (preco_venda >= 0 AND custo >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS fornecedor_produto (
  fornecedor_id INT UNSIGNED NOT NULL,
  produto_id INT UNSIGNED NOT NULL,
  codigo_fornecedor VARCHAR(60) NULL,
  custo_atual DECIMAL(12,2) NOT NULL DEFAULT 0,
  PRIMARY KEY (fornecedor_id, produto_id),
  CONSTRAINT fk_fornecedor_produto_fornecedor FOREIGN KEY (fornecedor_id)
    REFERENCES fornecedores (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_fornecedor_produto_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT ck_fornecedor_produto_custo CHECK (custo_atual >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS estoque (
  produto_id INT UNSIGNED NOT NULL,
  quantidade INT UNSIGNED NOT NULL DEFAULT 0,
  atualizado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (produto_id),
  CONSTRAINT fk_estoque_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS kits (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome VARCHAR(120) NOT NULL,
  descricao VARCHAR(255) NULL,
  preco_venda DECIMAL(12,2) NOT NULL,
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  criado_em TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  UNIQUE KEY uq_kits_nome (nome),
  CONSTRAINT ck_kits_preco CHECK (preco_venda >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS itens_kit (
  kit_id INT UNSIGNED NOT NULL,
  produto_id INT UNSIGNED NOT NULL,
  quantidade INT UNSIGNED NOT NULL,
  PRIMARY KEY (kit_id, produto_id),
  CONSTRAINT fk_itens_kit_kit FOREIGN KEY (kit_id)
    REFERENCES kits (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_itens_kit_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_itens_kit_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS vendas (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  cliente_id INT UNSIGNED NULL,
  usuario_id INT UNSIGNED NOT NULL,
  status ENUM('CONCLUIDA', 'CANCELADA') NOT NULL DEFAULT 'CONCLUIDA',
  subtotal DECIMAL(12,2) NOT NULL,
  desconto DECIMAL(12,2) NOT NULL DEFAULT 0,
  total DECIMAL(12,2) NOT NULL,
  data_venda TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY idx_vendas_data (data_venda),
  KEY idx_vendas_cliente (cliente_id),
  CONSTRAINT fk_vendas_cliente FOREIGN KEY (cliente_id)
    REFERENCES clientes (id) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT fk_vendas_usuario FOREIGN KEY (usuario_id)
    REFERENCES usuarios (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND total >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS itens_venda (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  venda_id BIGINT UNSIGNED NOT NULL,
  produto_id INT UNSIGNED NULL,
  kit_id INT UNSIGNED NULL,
  quantidade INT UNSIGNED NOT NULL,
  preco_unitario DECIMAL(12,2) NOT NULL,
  desconto DECIMAL(12,2) NOT NULL DEFAULT 0,
  total DECIMAL(12,2) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_itens_venda_produto (venda_id, produto_id),
  UNIQUE KEY uq_itens_venda_kit (venda_id, kit_id),
  KEY idx_itens_venda_produto (produto_id),
  KEY idx_itens_venda_kit (kit_id),
  CONSTRAINT fk_itens_venda_venda FOREIGN KEY (venda_id)
    REFERENCES vendas (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_itens_venda_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_itens_venda_kit FOREIGN KEY (kit_id)
    REFERENCES kits (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_itens_venda_valores CHECK (quantidade > 0 AND preco_unitario >= 0 AND total >= 0),
  CONSTRAINT ck_itens_venda_tipo CHECK ((produto_id IS NOT NULL AND kit_id IS NULL) OR (produto_id IS NULL AND kit_id IS NOT NULL))
) ENGINE=InnoDB;

-- Migração idempotente para bases criadas antes do cadastro de kits.
SET @coluna_kit := (
  SELECT COUNT(*) FROM information_schema.COLUMNS
  WHERE TABLE_SCHEMA = 'papelaria_db' AND TABLE_NAME = 'itens_venda' AND COLUMN_NAME = 'kit_id'
);
SET @sql_kit := IF(@coluna_kit = 0,
  'ALTER TABLE itens_venda ADD COLUMN kit_id INT UNSIGNED NULL AFTER produto_id, ADD KEY idx_itens_venda_kit (kit_id)',
  'SELECT 1');
PREPARE stmt_kit FROM @sql_kit;
EXECUTE stmt_kit;
DEALLOCATE PREPARE stmt_kit;

ALTER TABLE itens_venda MODIFY produto_id INT UNSIGNED NULL;

CREATE TABLE IF NOT EXISTS pedidos_compra (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  fornecedor_id INT UNSIGNED NOT NULL,
  usuario_id INT UNSIGNED NOT NULL,
  status ENUM('ABERTO', 'RECEBIDO', 'CANCELADO') NOT NULL DEFAULT 'ABERTO',
  data_pedido TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY idx_pedidos_fornecedor (fornecedor_id),
  CONSTRAINT fk_pedidos_fornecedor FOREIGN KEY (fornecedor_id)
    REFERENCES fornecedores (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_pedidos_usuario FOREIGN KEY (usuario_id)
    REFERENCES usuarios (id) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS itens_pedido_compra (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  pedido_id BIGINT UNSIGNED NOT NULL,
  produto_id INT UNSIGNED NOT NULL,
  quantidade INT UNSIGNED NOT NULL,
  custo_unitario DECIMAL(12,2) NOT NULL,
  total DECIMAL(12,2) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_itens_pedido_produto (pedido_id, produto_id),
  KEY idx_itens_pedido_produto (produto_id),
  CONSTRAINT fk_itens_pedido_pedido FOREIGN KEY (pedido_id)
    REFERENCES pedidos_compra (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_itens_pedido_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_itens_pedido_valores CHECK (quantidade > 0 AND custo_unitario >= 0 AND total >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS movimentacoes_estoque (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  produto_id INT UNSIGNED NOT NULL,
  usuario_id INT UNSIGNED NOT NULL,
  tipo ENUM('ENTRADA', 'SAIDA', 'AJUSTE') NOT NULL,
  quantidade INT UNSIGNED NOT NULL,
  motivo VARCHAR(255) NOT NULL,
  data_movimentacao TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY idx_movimentacoes_produto_data (produto_id, data_movimentacao),
  CONSTRAINT fk_movimentacoes_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT fk_movimentacoes_usuario FOREIGN KEY (usuario_id)
    REFERENCES usuarios (id) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT ck_movimentacoes_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS promocoes (
  id INT UNSIGNED NOT NULL AUTO_INCREMENT,
  nome VARCHAR(100) NOT NULL,
  percentual_desconto DECIMAL(5,2) NOT NULL,
  inicio DATETIME NOT NULL,
  fim DATETIME NOT NULL,
  ativo BOOLEAN NOT NULL DEFAULT TRUE,
  PRIMARY KEY (id),
  UNIQUE KEY uq_promocoes_nome (nome),
  CONSTRAINT ck_promocoes_periodo CHECK (fim > inicio),
  CONSTRAINT ck_promocoes_desconto CHECK (percentual_desconto > 0 AND percentual_desconto <= 100)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS promocao_produto (
  promocao_id INT UNSIGNED NOT NULL,
  produto_id INT UNSIGNED NOT NULL,
  PRIMARY KEY (promocao_id, produto_id),
  CONSTRAINT fk_promocao_produto_promocao FOREIGN KEY (promocao_id)
    REFERENCES promocoes (id) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT fk_promocao_produto_produto FOREIGN KEY (produto_id)
    REFERENCES produtos (id) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS auditoria (
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  usuario_id INT UNSIGNED NULL,
  operacao VARCHAR(30) NOT NULL,
  entidade VARCHAR(80) NOT NULL,
  registro_id VARCHAR(80) NULL,
  detalhes VARCHAR(1000) NULL,
  data_operacao TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY idx_auditoria_data (data_operacao),
  KEY idx_auditoria_usuario (usuario_id),
  CONSTRAINT fk_auditoria_usuario FOREIGN KEY (usuario_id)
    REFERENCES usuarios (id) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB;

INSERT IGNORE INTO categorias (nome, descricao) VALUES
  ('Material escolar', 'Cadernos, lápis, canetas e itens para estudantes'),
  ('Escritório', 'Materiais de uso diário para escritórios'),
  ('Informática', 'Acessórios e periféricos de informática'),
  ('Livros', 'Livros e materiais didáticos'),
  ('Impressão', 'Papel, tintas e suprimentos para impressão');

INSERT IGNORE INTO fornecedores (nome, documento, email, telefone) VALUES
  ('Distribuidora Central', '12.345.678/0001-90', 'vendas@distribuidoracentral.example', '(11) 3000-1000'),
  ('Papel & Cia', '98.765.432/0001-10', 'contato@papelcia.example', '(11) 3000-2000'),
  ('Tech Suprimentos', '11.222.333/0001-44', 'comercial@techsuprimentos.example', '(11) 3000-3000');

INSERT IGNORE INTO clientes (nome, documento, email, telefone, endereco) VALUES
  ('Mariana Oliveira', '123.456.789-09', 'mariana@example.com', '(11) 98888-1111', 'Rua das Flores, 100'),
  ('Escritório Horizonte', '45.678.901/0001-23', 'compras@horizonte.example', '(11) 97777-2222', 'Av. Central, 500');

INSERT IGNORE INTO produtos (categoria_id, sku, nome, descricao, preco_venda, custo, estoque_minimo)
SELECT c.id, dados.sku, dados.nome, dados.descricao, dados.preco, dados.custo, dados.minimo
FROM (
  SELECT 'ESC-001' sku, 'Caderno universitário 10 matérias' nome, 'Capa dura, 200 folhas' descricao, 29.90 preco, 18.00 custo, 10 minimo, 'Material escolar' categoria
  UNION ALL SELECT 'ESC-002', 'Caneta esferográfica azul', 'Ponta média 1.0 mm', 2.50, 0.90, 20, 'Material escolar'
  UNION ALL SELECT 'ESC-003', 'Lápis grafite HB', 'Lápis para escrita e desenho', 1.80, 0.60, 20, 'Material escolar'
  UNION ALL SELECT 'ESC-004', 'Estojo escolar', 'Estojo com dois compartimentos', 24.90, 14.00, 5, 'Material escolar'
  UNION ALL SELECT 'ESC-005', 'Kit marca-texto', 'Conjunto com quatro cores', 14.50, 8.00, 8, 'Material escolar'
  UNION ALL SELECT 'ESC-006', 'Mochila escolar', 'Mochila reforçada para uso diário', 119.90, 72.00, 3, 'Material escolar'
  UNION ALL SELECT 'ESC-007', 'Régua 30 cm', 'Régua transparente', 3.90, 1.20, 10, 'Material escolar'
  UNION ALL SELECT 'ESC-008', 'Borracha branca', 'Borracha macia escolar', 1.50, 0.45, 20, 'Material escolar'
  UNION ALL SELECT 'ESC-009', 'Tesoura escolar', 'Tesoura sem ponta', 9.90, 5.00, 6, 'Material escolar'
  UNION ALL SELECT 'ESC-010', 'Cola branca 90 g', 'Adesivo escolar lavável', 6.50, 3.10, 8, 'Material escolar'
  UNION ALL SELECT 'ESC-011', 'Pasta catálogo', 'Pasta com 50 envelopes', 32.90, 19.00, 5, 'Escritório'
  UNION ALL SELECT 'ESC-012', 'Papel sulfite A4', 'Resma com 500 folhas', 34.90, 25.00, 10, 'Escritório'
  UNION ALL SELECT 'INF-001', 'Mouse óptico USB', 'Mouse com fio, 1200 DPI', 39.90, 22.00, 4, 'Informática'
  UNION ALL SELECT 'INF-002', 'Teclado USB ABNT2', 'Teclado com fio padrão brasileiro', 79.90, 48.00, 4, 'Informática'
  UNION ALL SELECT 'IMP-001', 'Cartucho de tinta preto', 'Cartucho compatível para impressora', 89.90, 55.00, 3, 'Impressão'
  UNION ALL SELECT 'LIV-001', 'Agenda escolar', 'Agenda diária permanente', 22.90, 13.00, 5, 'Livros'
) AS dados
JOIN categorias c ON c.nome = dados.categoria;

INSERT IGNORE INTO estoque (produto_id, quantidade)
SELECT id, CASE sku
  WHEN 'ESC-001' THEN 24 WHEN 'ESC-002' THEN 60 WHEN 'ESC-003' THEN 50
  WHEN 'ESC-004' THEN 12 WHEN 'ESC-005' THEN 18 WHEN 'ESC-006' THEN 7
  WHEN 'ESC-007' THEN 30 WHEN 'ESC-008' THEN 45 WHEN 'ESC-009' THEN 16
  WHEN 'ESC-010' THEN 20 WHEN 'ESC-011' THEN 10 WHEN 'ESC-012' THEN 15
  WHEN 'INF-001' THEN 8 WHEN 'INF-002' THEN 6 WHEN 'IMP-001' THEN 5
  WHEN 'LIV-001' THEN 9 ELSE 0 END
FROM produtos
WHERE sku IN ('ESC-001','ESC-002','ESC-003','ESC-004','ESC-005','ESC-006','ESC-007','ESC-008',
              'ESC-009','ESC-010','ESC-011','ESC-012','INF-001','INF-002','IMP-001','LIV-001');

INSERT IGNORE INTO fornecedor_produto (fornecedor_id, produto_id, codigo_fornecedor, custo_atual)
SELECT f.id, p.id, CONCAT('FOR-', p.sku), p.custo
FROM fornecedores f CROSS JOIN produtos p
WHERE (f.nome = 'Distribuidora Central' AND p.sku LIKE 'ESC-%')
   OR (f.nome = 'Papel & Cia' AND p.sku IN ('ESC-001','ESC-011','ESC-012','LIV-001'))
   OR (f.nome = 'Tech Suprimentos' AND p.sku IN ('INF-001','INF-002','IMP-001'));

INSERT IGNORE INTO promocoes (nome, percentual_desconto, inicio, fim, ativo) VALUES
  ('Volta às aulas', 10.00, CURRENT_DATE(), DATE_ADD(CURRENT_DATE(), INTERVAL 60 DAY), TRUE);

INSERT IGNORE INTO promocao_produto (promocao_id, produto_id)
SELECT pr.id, p.id
FROM promocoes pr CROSS JOIN produtos p
WHERE pr.nome = 'Volta às aulas' AND p.sku IN ('ESC-001','ESC-002','ESC-003','ESC-005');

INSERT IGNORE INTO kits (nome, descricao, preco_venda, ativo) VALUES
  ('Kit estudante', 'Caderno, caneta, lápis e borracha', 34.90, TRUE),
  ('Kit escrita', 'Caneta, lápis e borracha', 5.50, TRUE);

INSERT IGNORE INTO itens_kit (kit_id, produto_id, quantidade)
SELECT k.id, p.id, CASE p.sku
  WHEN 'ESC-001' THEN 1
  WHEN 'ESC-002' THEN 2
  WHEN 'ESC-003' THEN 2
  WHEN 'ESC-008' THEN 1
END
FROM kits k JOIN produtos p ON
  (k.nome = 'Kit estudante' AND p.sku IN ('ESC-001','ESC-002','ESC-003','ESC-008'))
  OR (k.nome = 'Kit escrita' AND p.sku IN ('ESC-002','ESC-003','ESC-008'))
WHERE p.sku IS NOT NULL;
