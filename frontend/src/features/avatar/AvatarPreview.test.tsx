import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { AvatarPreview } from './AvatarPreview';

describe('AvatarPreview', () => {
  it('compone capas modulares y aplica la animación seleccionada', () => {
    const { container } = render(
      <AvatarPreview
        bodyCode="body-tall"
        faceCode="face-wink"
        outfitCode="outfit-creator"
        hatCode="hat-beret"
        accessoryCode="accessory-glasses"
        backpackCode="backpack-satchel"
        effectCode="effect-sparkles"
        bodyColor="#6C4DF6"
        outfitColor="#C8F169"
        material="glossy"
        animation="bounce"
      />,
    );

    const svg = screen.getByRole('img', { name: 'Vista previa modular de tu avatar' });
    expect(svg).toHaveAttribute('data-animation', 'bounce');
    expect(svg).toHaveAttribute('data-material', 'glossy');
    expect(screen.getByRole('img').parentElement).toHaveClass('avatar-animation-bounce');

    for (const layer of ['backpack', 'body', 'outfit', 'face', 'hat', 'accessory', 'effect']) {
      expect(container.querySelector(`[data-layer="${layer}"]`)).not.toBeNull();
    }
  });

  it('aplica colores por defecto cuando recibe un color vacío o inválido', () => {
    const { container } = render(
      <AvatarPreview
        bodyCode="body-round"
        faceCode="face-smile"
        outfitCode="outfit-explorer"
        bodyColor=""
        outfitColor="negro"
        material="matte"
        animation="idle"
      />,
    );

    expect(container.querySelector('[data-layer="body"]')).toHaveAttribute('fill', '#6C4DF6');
    expect(container.querySelector('[data-layer="outfit"] path')).toHaveAttribute('fill', '#C8F169');
  });

  it('omite las capas opcionales cuando no hay complementos', () => {
    const { container } = render(
      <AvatarPreview
        bodyCode="body-round"
        faceCode="face-smile"
        outfitCode="outfit-explorer"
        bodyColor="#6C4DF6"
        outfitColor="#C8F169"
        material="matte"
        animation="idle"
      />,
    );

    expect(container.querySelector('[data-layer="hat"]')).toBeNull();
    expect(container.querySelector('[data-layer="backpack"]')).toBeNull();
    expect(container.querySelector('[data-layer="effect"]')).toBeNull();
  });
});
